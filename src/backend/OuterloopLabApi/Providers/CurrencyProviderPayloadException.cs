namespace OuterloopLabApi.Providers;

public sealed class CurrencyProviderPayloadException : Exception
{
    public CurrencyProviderPayloadException(string message, Exception? inner = null) : base(message, inner)
    {
    }
}
