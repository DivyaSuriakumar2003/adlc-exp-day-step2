namespace OuterloopLabApi.Providers;

public sealed class ProviderRateResult
{
    public decimal Rate { get; init; }
    public string ProviderDate { get; init; } = string.Empty;
    public string ProviderRawJson { get; init; } = string.Empty;
}
