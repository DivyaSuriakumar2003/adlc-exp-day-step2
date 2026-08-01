namespace OuterloopLabApi.Controllers;

public sealed class CreateConversionResponse
{
    public string auditId { get; set; } = string.Empty;
    public decimal convertedAmount { get; set; }
    public decimal rate { get; set; }
    public string providerDate { get; set; } = string.Empty;
    public DateTime executedAtUtc { get; set; }
}
