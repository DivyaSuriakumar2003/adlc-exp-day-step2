namespace OuterloopLabApi.Providers;

public interface ICurrencyConversionProvider
{
    Task<ProviderRateResult> GetRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken);
}
