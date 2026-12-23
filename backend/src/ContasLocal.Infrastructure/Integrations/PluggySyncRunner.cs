using System.Globalization;
using System.Net;
using System.Text.Json;
using ContasLocal.Application.Sync;
using ContasLocal.Domain.Entities;
using ContasLocal.Domain.Services;
using ContasLocal.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace ContasLocal.Infrastructure.Integrations;

public sealed record PluggyConnection(string Bank, string ItemId);

public sealed record PluggySettings(string ClientId, string ClientSecret, IReadOnlyList<PluggyConnection> Connections)
{
    public int MaxConnections { get; init; } = 5;
    public string? ValidationError { get; init; }
    public bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId)
        && !string.IsNullOrWhiteSpace(ClientSecret)
        && Connections.Count > 0
        && ValidationError is null;

    public string? ConfigurationError => string.IsNullOrWhiteSpace(ClientId) || string.IsNullOrWhiteSpace(ClientSecret)
        ? "Credenciais da Pluggy não configuradas."
            : ValidationError ?? (Connections.Count == 0 ? "Nenhuma conexão Pluggy foi configurada." : null);

    public static PluggySettings FromConfiguration(IConfiguration configuration)
    {
        var clientId = configuration["PLUGGY_CLIENT_ID"] ?? string.Empty;
        var clientSecret = configuration["PLUGGY_CLIENT_SECRET"] ?? string.Empty;
        var connections = new List<PluggyConnection>();
        var rawConnections = configuration["PLUGGY_ITEMS_JSON"];
        string? validationError = null;

        if (!string.IsNullOrWhiteSpace(rawConnections))
        {
            try
            {
                using var document = JsonDocument.Parse(rawConnections);
                if (document.RootElement.ValueKind == JsonValueKind.Array)
                {
                    foreach (var entry in document.RootElement.EnumerateArray())
                    {
                        var bank = PluggyApiClient.ReadString(entry, "bank")?.Trim();
                        var itemId = PluggyApiClient.ReadString(entry, "itemId")?.Trim();
                        if (!string.IsNullOrWhiteSpace(bank) && !string.IsNullOrWhiteSpace(itemId))
                            connections.Add(new PluggyConnection(bank, itemId));
                        else
                            validationError = "Cada conexão precisa informar bank e itemId.";
                    }
                }
                else
                    validationError = "PLUGGY_ITEMS_JSON precisa conter uma lista JSON.";
            }
            catch (JsonException)
            {
                validationError = "PLUGGY_ITEMS_JSON precisa conter um JSON válido.";
            }
        }

        var maxConnections = 5;
        var rawMaxConnections = configuration["PLUGGY_MAX_CONNECTIONS"];
        if (!string.IsNullOrWhiteSpace(rawMaxConnections)
            && (!int.TryParse(rawMaxConnections, CultureInfo.InvariantCulture, out maxConnections) || maxConnections < 1))
        {
            maxConnections = 5;
            validationError = "PLUGGY_MAX_CONNECTIONS precisa ser um inteiro positivo.";
        }

        if (connections.Count > maxConnections)
            validationError = $"A configuração informa {connections.Count} conexões, acima do limite configurado de {maxConnections}.";
        return new PluggySettings(clientId, clientSecret, connections)
        {
            MaxConnections = maxConnections,
            ValidationError = validationError
        };
    }
}

public sealed class PluggySyncRunner(
    PluggyApiClient pluggy,
    IDbContextFactory<FinanceDbContext> contextFactory,
    PluggySettings settings) : IPluggySyncRunner
{
    public async Task RunAsync(CancellationToken cancellationToken)
    {
        if (!settings.IsConfigured)
            throw new InvalidOperationException(settings.ConfigurationError);

        var apiKey = await pluggy.AuthenticateAsync(settings.ClientId, settings.ClientSecret, cancellationToken);
        foreach (var connection in settings.Connections)
        {
            var remoteAccounts = await pluggy.GetAccountsAsync(apiKey, connection.ItemId, cancellationToken);
            foreach (var remote in remoteAccounts)
                await SyncAccountAsync(apiKey, connection, remote, cancellationToken);
        }
    }

    private async Task SyncAccountAsync(string apiKey, PluggyConnection connection, JsonElement remote, CancellationToken cancellationToken)
    {
        var externalAccountId = PluggyApiClient.ReadString(remote, "id");
        if (string.IsNullOrWhiteSpace(externalAccountId))
            return;

        var type = PluggyApiClient.ReadString(remote, "type");
        var kind = string.Equals(type, "CREDIT", StringComparison.OrdinalIgnoreCase) ? "cartao" : "conta";
        var accountName = PluggyApiClient.ReadString(remote, "name")
            ?? PluggyApiClient.ReadString(remote, "marketingName")
            ?? connection.Bank;

        await using var db = await contextFactory.CreateDbContextAsync(cancellationToken);
        var account = await db.Accounts.SingleOrDefaultAsync(candidate =>
            candidate.ExternalAccountId == externalAccountId, cancellationToken);
        if (account is null)
        {
            account = new Account
            {
                Bank = connection.Bank,
                Name = accountName,
                Kind = kind,
                Provider = "pluggy",
                ExternalItemId = connection.ItemId,
                ExternalAccountId = externalAccountId
            };
            db.Accounts.Add(account);
            await db.SaveChangesAsync(cancellationToken);
        }
        else
        {
            account.Bank = connection.Bank;
            account.Name = accountName;
            account.Kind = kind;
            account.Provider = "pluggy";
            account.ExternalItemId = connection.ItemId;
            await db.SaveChangesAsync(cancellationToken);
        }

        var billMonths = new Dictionary<string, string>(StringComparer.Ordinal);
        if (kind == "cartao")
        {
            IReadOnlyList<JsonElement> bills;
            try
            {
                bills = await pluggy.GetBillsAsync(apiKey, externalAccountId, cancellationToken);
            }
            catch (PluggyRemoteException exception) when (exception.StatusCode is
                       HttpStatusCode.BadRequest or HttpStatusCode.Forbidden or HttpStatusCode.NotFound or HttpStatusCode.UnprocessableEntity)
            {
                bills = [];
            }

            foreach (var bill in bills)
            {
                var billId = PluggyApiClient.ReadString(bill, "id");
                var closingDate = ReadDate(PluggyApiClient.ReadString(bill, "billClosingDate"));
                var dueDate = ReadDate(PluggyApiClient.ReadString(bill, "dueDate"));
                var billMonth = (closingDate ?? dueDate)?.ToString("yyyy-MM", CultureInfo.InvariantCulture);
                if (string.IsNullOrWhiteSpace(billId) || string.IsNullOrWhiteSpace(billMonth))
                    continue;

                billMonths[billId] = billMonth;
                var invoice = await db.Invoices
                    .Include(candidate => candidate.FinanceCharges)
                    .Include(candidate => candidate.Payments)
                    .SingleOrDefaultAsync(candidate => candidate.ProviderBillId == billId, cancellationToken);
                if (invoice is null)
                {
                    invoice = new Invoice { ProviderBillId = billId, AccountId = account.Id };
                    db.Invoices.Add(invoice);
                }
                invoice.AccountId = account.Id;
                invoice.BillMonth = billMonth;
                invoice.ClosingDate = closingDate;
                invoice.DueDate = dueDate;
                invoice.TotalAmount = PluggyApiClient.ReadDecimal(bill, "totalAmount");
                invoice.CurrencyCode = PluggyApiClient.ReadString(bill, "totalAmountCurrencyCode") ?? "BRL";
                invoice.MinimumPaymentAmount = ReadOptionalDecimal(bill, "minimumPaymentAmount");
                invoice.AllowsInstallments = ReadOptionalBoolean(bill, "allowsInstallments");
                var remoteCharges = ReadArray(bill, "financeCharges");
                if (remoteCharges is not null)
                {
                    invoice.FinanceCharges.Clear();
                    foreach (var charge in remoteCharges)
                    {
                        invoice.FinanceCharges.Add(new InvoiceFinanceCharge
                        {
                            ProviderChargeId = PluggyApiClient.ReadString(charge, "id"),
                            Type = PluggyApiClient.ReadString(charge, "type") ?? "OTHER",
                            Amount = PluggyApiClient.ReadDecimal(charge, "amount"),
                            CurrencyCode = PluggyApiClient.ReadString(charge, "currencyCode") ?? invoice.CurrencyCode,
                            AdditionalInfo = Truncate(PluggyApiClient.ReadString(charge, "additionalInfo"), 240)
                        });
                    }
                }
                var remotePayments = ReadArray(bill, "payments");
                if (remotePayments is not null)
                {
                    invoice.Payments.Clear();
                    foreach (var payment in remotePayments)
                    {
                        invoice.Payments.Add(new InvoicePayment
                        {
                            ProviderPaymentId = PluggyApiClient.ReadString(payment, "id"),
                            ValueType = PluggyApiClient.ReadString(payment, "valueType") ?? "UNKNOWN",
                            PaymentDate = ReadDate(PluggyApiClient.ReadString(payment, "paymentDate")),
                            PaymentMode = Truncate(PluggyApiClient.ReadString(payment, "paymentMode"), 80),
                            Amount = PluggyApiClient.ReadDecimal(payment, "amount"),
                            CurrencyCode = PluggyApiClient.ReadString(payment, "currencyCode") ?? invoice.CurrencyCode
                        });
                    }
                }
            }
        }

        var transactions = await pluggy.GetTransactionsAsync(apiKey, externalAccountId, cancellationToken);
        foreach (var remoteTransaction in transactions)
        {
            var externalId = PluggyApiClient.ReadString(remoteTransaction, "id");
            var postedOn = ReadDate(PluggyApiClient.ReadString(remoteTransaction, "date"));
            if (string.IsNullOrWhiteSpace(externalId) || postedOn is null)
                continue;

            var description = (PluggyApiClient.ReadString(remoteTransaction, "description") ?? "Lançamento Open Finance")
                .Trim();
            if (description.Length > 240)
                description = description[..240];
            var amount = PluggyApiClient.ReadDecimal(remoteTransaction, "amount");
            var billId = ReadNestedString(remoteTransaction, "creditCardMetadata", "billId")
                ?? PluggyApiClient.ReadString(remoteTransaction, "billId");
            var billMonth = billId is not null && billMonths.TryGetValue(billId, out var knownMonth)
                ? knownMonth
                : kind == "cartao" ? postedOn.Value.ToString("yyyy-MM", CultureInfo.InvariantCulture) : null;

            var transaction = await db.Transactions.SingleOrDefaultAsync(candidate =>
                candidate.ProviderTransactionId == externalId, cancellationToken);
            if (transaction is null)
            {
                transaction = new FinancialTransaction
                {
                    AccountId = account.Id,
                    Provider = "pluggy",
                    ProviderTransactionId = externalId
                };
                db.Transactions.Add(transaction);
            }

            transaction.AccountId = account.Id;
            transaction.PostedOn = postedOn.Value;
            transaction.Description = description;
            transaction.Amount = amount;
            transaction.Category = TransactionCategorizer.Categorize(description, amount, kind == "cartao");
            transaction.BillMonth = billMonth;
            transaction.ProviderBillId = billId;
            transaction.InstallmentNumber = ReadNestedInt(remoteTransaction, "creditCardMetadata", "installmentNumber");
            transaction.TotalInstallments = ReadNestedInt(remoteTransaction, "creditCardMetadata", "totalInstallments");
            transaction.InstallmentPurchaseTotalAmount = ReadNestedDecimal(remoteTransaction, "creditCardMetadata", "totalAmount");
            transaction.PaymentType = ReadNestedString(remoteTransaction, "creditCardMetadata", "paymentType");
            transaction.PurchaseDate = ReadDate(ReadNestedString(remoteTransaction, "creditCardMetadata", "purchaseDate"));
            transaction.ProviderStatus = PluggyApiClient.ReadString(remoteTransaction, "status");
            transaction.BillForecastMonth = ReadMonth(ReadNestedString(remoteTransaction, "creditCardMetadata", "billForecastDate"));
            transaction.OperationType = PluggyApiClient.ReadString(remoteTransaction, "operationType");
            transaction.OperationTypeAdditionalInfo = PluggyApiClient.ReadString(remoteTransaction, "operationTypeAdditionalInfo");
            transaction.ProviderCategory = Truncate(PluggyApiClient.ReadString(remoteTransaction, "category"), 120);
            transaction.ProviderCategoryId = Truncate(PluggyApiClient.ReadString(remoteTransaction, "categoryId"), 80);
            transaction.MerchantName = ReadNestedTruncated(remoteTransaction, "merchant", "name", 160);
            transaction.MerchantBusinessName = ReadNestedTruncated(remoteTransaction, "merchant", "businessName", 200);
            transaction.MerchantCnpj = ReadNestedTruncated(remoteTransaction, "merchant", "cnpj", 24);
            transaction.MerchantCnae = ReadNestedTruncated(remoteTransaction, "merchant", "cnae", 24);
            transaction.MerchantCategory = ReadNestedTruncated(remoteTransaction, "merchant", "category", 120);
            transaction.PayeeMcc = ReadNestedInt(remoteTransaction, "creditCardMetadata", "payeeMCC")
                ?? ReadOptionalInt(remoteTransaction, "payeeMCC");
            transaction.BillPostDate = ReadDate(ReadNestedString(remoteTransaction, "creditCardMetadata", "billPostDate")
                ?? PluggyApiClient.ReadString(remoteTransaction, "billPostDate"));
            transaction.TransactionDateTime = ReadDateTimeOffset(PluggyApiClient.ReadString(remoteTransaction, "transactionDateTime"));
            transaction.FeeType = ReadNestedTruncated(remoteTransaction, "creditCardMetadata", "feeType", 80)
                ?? Truncate(PluggyApiClient.ReadString(remoteTransaction, "feeType"), 80);
            transaction.FeeTypeAdditionalInfo = ReadNestedTruncated(remoteTransaction, "creditCardMetadata", "feeTypeAdditionalInfo", 240)
                ?? Truncate(PluggyApiClient.ReadString(remoteTransaction, "feeTypeAdditionalInfo"), 240);
            transaction.OtherCreditsType = ReadNestedTruncated(remoteTransaction, "creditCardMetadata", "otherCreditsType", 80)
                ?? Truncate(PluggyApiClient.ReadString(remoteTransaction, "otherCreditsType"), 80);
            transaction.OtherCreditsAdditionalInfo = ReadNestedTruncated(remoteTransaction, "creditCardMetadata", "otherCreditsAdditionalInfo", 240)
                ?? Truncate(PluggyApiClient.ReadString(remoteTransaction, "otherCreditsAdditionalInfo"), 240);
        }

        await db.SaveChangesAsync(cancellationToken);
    }

    private static DateOnly? ReadDate(string? value) =>
        value is not null && DateOnly.TryParse(value.AsSpan(0, Math.Min(value.Length, 10)), CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var date) ? date : null;

    private static string? ReadMonth(string? value) =>
        value is { Length: >= 7 } && DateOnly.TryParseExact($"{value[..7]}-01", "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out _) ? value[..7] : null;

    private static string? ReadNestedString(JsonElement root, string parentName, string childName) =>
        PluggyApiClient.TryGetProperty(root, parentName, out var parent)
            ? PluggyApiClient.ReadString(parent, childName)
            : null;

    private static string? ReadNestedTruncated(JsonElement root, string parentName, string childName, int maxLength) =>
        Truncate(ReadNestedString(root, parentName, childName), maxLength);

    private static string? Truncate(string? value, int maxLength) =>
        value is { Length: > 0 } ? value[..Math.Min(value.Length, maxLength)] : null;

    private static IReadOnlyList<JsonElement>? ReadArray(JsonElement root, string propertyName) =>
        PluggyApiClient.TryGetProperty(root, propertyName, out var value) && value.ValueKind == JsonValueKind.Array
            ? value.EnumerateArray().Select(item => item.Clone()).ToArray()
            : null;

    private static decimal? ReadOptionalDecimal(JsonElement root, string propertyName) =>
        PluggyApiClient.TryGetProperty(root, propertyName, out var value) && value.TryGetDecimal(out var amount)
            ? amount
            : null;

    private static bool? ReadOptionalBoolean(JsonElement root, string propertyName) =>
        PluggyApiClient.TryGetProperty(root, propertyName, out var value) && value.ValueKind is JsonValueKind.True or JsonValueKind.False
            ? value.GetBoolean()
            : null;

    private static int? ReadOptionalInt(JsonElement root, string propertyName) =>
        PluggyApiClient.TryGetProperty(root, propertyName, out var value) && value.TryGetInt32(out var number)
            ? number
            : null;

    private static DateTimeOffset? ReadDateTimeOffset(string? value) =>
        value is not null && DateTimeOffset.TryParse(value, CultureInfo.InvariantCulture, DateTimeStyles.AssumeUniversal, out var dateTime)
            ? dateTime
            : null;

    private static int? ReadNestedInt(JsonElement root, string parentName, string childName) =>
        PluggyApiClient.TryGetProperty(root, parentName, out var parent)
        && PluggyApiClient.TryGetProperty(parent, childName, out var value)
        && value.TryGetInt32(out var number)
            ? number
            : null;

    private static decimal? ReadNestedDecimal(JsonElement root, string parentName, string childName) =>
        PluggyApiClient.TryGetProperty(root, parentName, out var parent)
        && PluggyApiClient.TryGetProperty(parent, childName, out var value)
        && value.TryGetDecimal(out var amount)
            ? amount
            : null;
}
