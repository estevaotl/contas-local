namespace ContasLocal.Domain.Services;

public static class TransactionCategorizer
{
    private static readonly (string Category, string[] Keywords)[] Rules =
    [
        ("Alimentação", ["restaurante", "ifood", "uber eats", "padaria", "cafe", "cafeteria", "lanchonete"]),
        ("Casa", ["aluguel", "condominio", "energia", "luz", "agua", "internet", "gas"]),
        ("Compras", ["amazon", "mercado livre", "shopee", "loja", "magazine", "renner", "shein"]),
        ("Educação", ["curso", "escola", "faculdade", "udemy", "livro"]),
        ("Lazer", ["cinema", "spotify", "netflix", "show", "steam", "playstation"]),
        ("Mercado", ["mercado", "supermercado", "carrefour", "assai", "atacadao", "pao de acucar"]),
        ("Saúde", ["farmacia", "drogaria", "hospital", "clinica", "dentista", "laboratorio"]),
        ("Serviços", ["servico", "assinatura", "icloud", "google", "microsoft"]),
        ("Transporte", ["uber", "99app", "posto", "combustivel", "gasolina", "estacionamento", "metro"]),
        ("Viagens", ["hotel", "airbnb", "booking", "azul", "latam", "gol linhas", "passagem"]),
        ("Transferências", ["pix enviado", "pix recebido", "transferencia", "ted", "doc"]),
        ("Renda", ["salario", "proventos", "pagamento recebido", "rendimento"])
    ];

    public static string Categorize(string description, decimal amount, bool creditCard = false)
    {
        var normalized = Normalize(description);
        foreach (var (category, keywords) in Rules)
        {
            if (keywords.Any(keyword => normalized.Contains(Normalize(keyword), StringComparison.Ordinal)))
                return category;
        }

        if (creditCard)
            return "Outros";
        return amount > 0 ? "Renda" : "Outros";
    }

    public static string MerchantKey(string? merchantCnpj, string? merchantName, string description)
    {
        var cnpj = new string((merchantCnpj ?? string.Empty).Where(char.IsDigit).ToArray());
        if (cnpj.Length > 0)
            return $"cnpj:{cnpj}";

        var identity = string.IsNullOrWhiteSpace(merchantName) ? description : merchantName;
        var normalizedIdentity = Normalize(identity);
        if (normalizedIdentity.Length > 255)
            normalizedIdentity = normalizedIdentity[..255];
        return $"name:{normalizedIdentity}";
    }

    private static string Normalize(string value)
    {
        var decomposed = value.Normalize(System.Text.NormalizationForm.FormKD);
        var chars = decomposed.Where(character => System.Globalization.CharUnicodeInfo.GetUnicodeCategory(character) != System.Globalization.UnicodeCategory.NonSpacingMark)
            .Select(character => char.IsLetterOrDigit(character) ? char.ToLowerInvariant(character) : ' ')
            .ToArray();
        return string.Join(' ', new string(chars).Split(' ', StringSplitOptions.RemoveEmptyEntries));
    }
}
