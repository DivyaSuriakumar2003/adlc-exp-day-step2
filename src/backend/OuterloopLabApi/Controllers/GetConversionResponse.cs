namespace OuterloopLabApi.Controllers;

public sealed class GetConversionResponse
{
    public string auditId { get; set; } = string.Empty;
    public decimal amount { get; set; }
    public string fromCurrency { get; set; } = string.Empty;
    public string toCurrency { get; set; } = string.Empty;

    public decimal rate { get; set; }
    public decimal convertedAmount { get; set; }
    public string providerDate { get; set; } = string.Empty;
    public DateTime executedAtUtc { get; set; }

    public string providerRawJson { get; set; } = string.Empty;
}
