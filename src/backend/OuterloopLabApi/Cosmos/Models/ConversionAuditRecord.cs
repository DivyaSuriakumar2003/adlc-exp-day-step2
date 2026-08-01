namespace OuterloopLabApi.Cosmos.Models;

using System.Text.Json.Serialization;

public sealed class ConversionAuditRecord
{
    // Cosmos partition key: fixed constant per audit type.
    public string auditType { get; set; } = "conversion";

    [JsonPropertyName("id")]
    public string auditId { get; set; } = string.Empty;

    public decimal sourceAmount { get; set; }
    public string sourceCurrency { get; set; } = string.Empty;
    public string targetCurrency { get; set; } = string.Empty;

    public decimal appliedRate { get; set; }
    public decimal convertedAmount { get; set; }

    public string providerDate { get; set; } = string.Empty;
    public string providerRawJson { get; set; } = string.Empty;
    public string providerName { get; set; } = string.Empty;
    public string providerBaseUrl { get; set; } = string.Empty;
    public string providerEndpoint { get; set; } = string.Empty;
    public DateTime providerResponseTimestamp { get; set; }

    public DateTime executedAtUtc { get; set; }
}
