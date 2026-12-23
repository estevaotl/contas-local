using ContasLocal.Domain.Services;

namespace ContasLocal.Tests;

public sealed class TransactionCategorizerTests
{
    [Theory]
    [InlineData("Padaria São João", "Alimentação")]
    [InlineData("PÃO DE AÇÚCAR", "Mercado")]
    [InlineData("Uber trip", "Transporte")]
    public void Categorize_RecognizesNormalizedMerchantKeywords(string description, string expectedCategory)
    {
        var category = TransactionCategorizer.Categorize(description, -42.90m, creditCard: true);

        Assert.Equal(expectedCategory, category);
    }

    [Fact]
    public void Categorize_UsesTransactionDirectionForUnknownDescriptions()
    {
        Assert.Equal("Renda", TransactionCategorizer.Categorize("Crédito sem descrição", 250m));
        Assert.Equal("Outros", TransactionCategorizer.Categorize("Compra sem descrição", -25m, creditCard: true));
    }
}
