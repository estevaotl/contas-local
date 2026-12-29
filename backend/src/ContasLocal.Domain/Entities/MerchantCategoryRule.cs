namespace ContasLocal.Domain.Entities;

public sealed class MerchantCategoryRule
{
    public int Id { get; set; }
    public string MerchantKey { get; set; } = string.Empty;
    public string MerchantName { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public DateTimeOffset UpdatedAtUtc { get; set; } = DateTimeOffset.UtcNow;
}
