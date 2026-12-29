using ContasLocal.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace ContasLocal.Infrastructure.Persistence;

public sealed class FinanceDbContext(DbContextOptions<FinanceDbContext> options) : DbContext(options)
{
    public DbSet<Account> Accounts => Set<Account>();
    public DbSet<FinancialTransaction> Transactions => Set<FinancialTransaction>();
    public DbSet<Invoice> Invoices => Set<Invoice>();
    public DbSet<SyncJob> SyncJobs => Set<SyncJob>();
    public DbSet<MerchantCategoryRule> MerchantCategoryRules => Set<MerchantCategoryRule>();
    public DbSet<ReportJob> ReportJobs => Set<ReportJob>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("finance");

        modelBuilder.Entity<Account>(entity =>
        {
            entity.ToTable("Accounts");
            entity.HasKey(account => account.Id);
            entity.Property(account => account.Bank).HasMaxLength(80).IsRequired();
            entity.Property(account => account.Name).HasMaxLength(120).IsRequired();
            entity.Property(account => account.Kind).HasMaxLength(20).IsRequired();
            entity.Property(account => account.Provider).HasMaxLength(30).IsRequired();
            entity.Property(account => account.ExternalItemId).HasMaxLength(120);
            entity.Property(account => account.ExternalAccountId).HasMaxLength(120);
            entity.HasIndex(account => account.ExternalAccountId).IsUnique().HasFilter("[ExternalAccountId] IS NOT NULL");
            entity.HasIndex(account => new { account.Bank, account.Kind });
        });

        modelBuilder.Entity<FinancialTransaction>(entity =>
        {
            entity.ToTable("Transactions");
            entity.HasKey(transaction => transaction.Id);
            entity.Property(transaction => transaction.Description).HasMaxLength(240).IsRequired();
            entity.Property(transaction => transaction.Category).HasMaxLength(80).IsRequired();
            entity.Property(transaction => transaction.BillMonth).HasMaxLength(7);
            entity.Property(transaction => transaction.ProviderBillId).HasMaxLength(120);
            entity.Property(transaction => transaction.InstallmentPurchaseTotalAmount).HasPrecision(18, 2);
            entity.Property(transaction => transaction.PaymentType).HasMaxLength(20);
            entity.Property(transaction => transaction.ProviderStatus).HasMaxLength(20);
            entity.Property(transaction => transaction.BillForecastMonth).HasMaxLength(7);
            entity.Property(transaction => transaction.OperationType).HasMaxLength(80);
            entity.Property(transaction => transaction.OperationTypeAdditionalInfo).HasMaxLength(240);
            entity.Property(transaction => transaction.ProviderCategory).HasMaxLength(120);
            entity.Property(transaction => transaction.ProviderCategoryId).HasMaxLength(80);
            entity.Property(transaction => transaction.MerchantName).HasMaxLength(160);
            entity.Property(transaction => transaction.MerchantBusinessName).HasMaxLength(200);
            entity.Property(transaction => transaction.MerchantCnpj).HasMaxLength(24);
            entity.Property(transaction => transaction.MerchantCnae).HasMaxLength(24);
            entity.Property(transaction => transaction.MerchantCategory).HasMaxLength(120);
            entity.Property(transaction => transaction.FeeType).HasMaxLength(80);
            entity.Property(transaction => transaction.FeeTypeAdditionalInfo).HasMaxLength(240);
            entity.Property(transaction => transaction.OtherCreditsType).HasMaxLength(80);
            entity.Property(transaction => transaction.OtherCreditsAdditionalInfo).HasMaxLength(240);
            entity.Property(transaction => transaction.Provider).HasMaxLength(30).IsRequired();
            entity.Property(transaction => transaction.ProviderTransactionId).HasMaxLength(120);
            entity.Property(transaction => transaction.Fingerprint).HasMaxLength(64);
            entity.Property(transaction => transaction.Amount).HasPrecision(18, 2);
            entity.Property(transaction => transaction.Notes).HasMaxLength(500).IsRequired();
            entity.HasIndex(transaction => transaction.ProviderTransactionId).IsUnique()
                .HasFilter("[ProviderTransactionId] IS NOT NULL");
            entity.HasIndex(transaction => transaction.Fingerprint).IsUnique()
                .HasFilter("[Fingerprint] IS NOT NULL");
            entity.HasIndex(transaction => new { transaction.BillMonth, transaction.AccountId, transaction.PostedOn });
            entity.HasOne(transaction => transaction.Account)
                .WithMany(account => account.Transactions)
                .HasForeignKey(transaction => transaction.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<Invoice>(entity =>
        {
            entity.ToTable("Invoices");
            entity.HasKey(invoice => invoice.Id);
            entity.Property(invoice => invoice.ProviderBillId).HasMaxLength(120).IsRequired();
            entity.Property(invoice => invoice.BillMonth).HasMaxLength(7).IsRequired();
            entity.Property(invoice => invoice.TotalAmount).HasPrecision(18, 2);
            entity.Property(invoice => invoice.MinimumPaymentAmount).HasPrecision(18, 2);
            entity.Property(invoice => invoice.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(invoice => invoice.ProviderBillId).IsUnique();
            entity.HasIndex(invoice => new { invoice.BillMonth, invoice.AccountId });
            entity.HasOne(invoice => invoice.Account)
                .WithMany(account => account.Invoices)
                .HasForeignKey(invoice => invoice.AccountId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvoiceFinanceCharge>(entity =>
        {
            entity.ToTable("InvoiceFinanceCharges");
            entity.HasKey(charge => charge.Id);
            entity.Property(charge => charge.ProviderChargeId).HasMaxLength(120);
            entity.Property(charge => charge.Type).HasMaxLength(80).IsRequired();
            entity.Property(charge => charge.Amount).HasPrecision(18, 2);
            entity.Property(charge => charge.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.Property(charge => charge.AdditionalInfo).HasMaxLength(240);
            entity.HasIndex(charge => charge.InvoiceId);
            entity.HasOne(charge => charge.Invoice)
                .WithMany(invoice => invoice.FinanceCharges)
                .HasForeignKey(charge => charge.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<InvoicePayment>(entity =>
        {
            entity.ToTable("InvoicePayments");
            entity.HasKey(payment => payment.Id);
            entity.Property(payment => payment.ProviderPaymentId).HasMaxLength(120);
            entity.Property(payment => payment.ValueType).HasMaxLength(80).IsRequired();
            entity.Property(payment => payment.PaymentMode).HasMaxLength(80);
            entity.Property(payment => payment.Amount).HasPrecision(18, 2);
            entity.Property(payment => payment.CurrencyCode).HasMaxLength(3).IsRequired();
            entity.HasIndex(payment => payment.InvoiceId);
            entity.HasOne(payment => payment.Invoice)
                .WithMany(invoice => invoice.Payments)
                .HasForeignKey(payment => payment.InvoiceId)
                .OnDelete(DeleteBehavior.Cascade);
        });

        modelBuilder.Entity<SyncJob>(entity =>
        {
            entity.ToTable("SyncJobs");
            entity.HasKey(job => job.Id);
            entity.Property(job => job.IdempotencyKey).HasMaxLength(128).IsRequired();
            entity.Property(job => job.Status).HasConversion<int>();
            entity.Property(job => job.LastError).HasMaxLength(500);
            entity.HasIndex(job => job.IdempotencyKey).IsUnique();
            entity.HasIndex(job => job.PublicId).IsUnique();
            entity.HasIndex(job => new { job.Status, job.AvailableAtUtc, job.CreatedAtUtc });
        });

        modelBuilder.Entity<MerchantCategoryRule>(entity =>
        {
            entity.ToTable("MerchantCategoryRules");
            entity.HasKey(rule => rule.Id);
            entity.Property(rule => rule.MerchantKey).HasMaxLength(260).IsRequired();
            entity.Property(rule => rule.MerchantName).HasMaxLength(160).IsRequired();
            entity.Property(rule => rule.Category).HasMaxLength(80).IsRequired();
            entity.HasIndex(rule => rule.MerchantKey).IsUnique();
        });

        modelBuilder.Entity<ReportJob>(entity =>
        {
            entity.ToTable("ReportJobs");
            entity.HasKey(job => job.Id);
            entity.Property(job => job.Month).HasMaxLength(7).IsRequired();
            entity.Property(job => job.Format).HasMaxLength(4).IsRequired();
            entity.Property(job => job.InstitutionBank).HasMaxLength(80);
            entity.Property(job => job.Status).HasConversion<int>();
            entity.Property(job => job.LastError).HasMaxLength(500);
            entity.Property(job => job.FileName).HasMaxLength(260);
            entity.Property(job => job.ContentType).HasMaxLength(120);
            entity.Property(job => job.Content).HasColumnType("varbinary(max)");
            entity.HasIndex(job => job.PublicId).IsUnique();
            entity.HasIndex(job => new { job.Status, job.AvailableAtUtc, job.CreatedAtUtc });
        });
    }
}
