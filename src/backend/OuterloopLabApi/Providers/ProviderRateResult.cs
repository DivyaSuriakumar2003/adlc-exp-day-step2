namespace OuterloopLabApi.Providers;

public sealed class ProviderRateResult
{
    public decimal Rate { get; init; }
    public string ProviderDate { get; init; } = string.Empty;
    public string ProviderRawJson { get; init; } = string.Empty;
    public string ProviderName { get; init; } = string.Empty;
    public string ProviderBaseUrl { get; init; } = string.Empty;
    public string ProviderEndpoint { get; init; } = string.Empty;
    public DateTime ProviderResponseTimestamp { get; init; }
}
