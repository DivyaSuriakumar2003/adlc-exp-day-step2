using System.Net;
using System.Net.Http;
using System.Text.Json;

namespace OuterloopLabApi.Providers;

public sealed class FrankfurterCurrencyProvider : ICurrencyConversionProvider
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly string _baseUrl;

    public FrankfurterCurrencyProvider(IHttpClientFactory httpClientFactory, string baseUrl)
    {
        _httpClientFactory = httpClientFactory;
        _baseUrl = baseUrl.TrimEnd('/');
    }

    public async Task<ProviderRateResult> GetRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken)
    {
        var endpoint = $"/v2/rate/{Uri.EscapeDataString(fromCurrency)}/{Uri.EscapeDataString(toCurrency)}";
        var requestUri = $"{_baseUrl}{endpoint}";
        var httpClient = _httpClientFactory.CreateClient();

        try
        {
            using var response = await httpClient.GetAsync(requestUri, cancellationToken);
            if (!response.IsSuccessStatusCode)
            {
                throw new CurrencyProviderUnavailableException($"Upstream provider returned {(int)response.StatusCode}");
            }

            var rawJson = await response.Content.ReadAsStringAsync(cancellationToken);
            using var doc = JsonDocument.Parse(rawJson);
            var root = doc.RootElement;

            // Flexible mapping: look for common property names.
            var rate = TryGetDecimal(root, new[] { "rate", "conversion_rate", "conversion_rates" });
            if (rate is null)
                throw new CurrencyProviderPayloadException("Upstream provider payload did not include a usable rate.");

            var providerDate = TryGetString(root, new[] { "date", "providerDate", "day" }) ?? string.Empty;

            return new ProviderRateResult
            {
                Rate = rate.Value,
                ProviderDate = providerDate,
                ProviderRawJson = rawJson,
                ProviderName = "Frankfurter",
                ProviderBaseUrl = _baseUrl,
                ProviderEndpoint = endpoint,
                ProviderResponseTimestamp = DateTime.UtcNow
            };
        }
        catch (CurrencyProviderUnavailableException)
        {
            throw;
        }
        catch (CurrencyProviderPayloadException)
        {
            throw;
        }
        catch (Exception ex) when (ex is HttpRequestException || ex is TaskCanceledException || ex is JsonException)
        {
            // Constraint: domain exceptions, not raw network/serialization errors.
            throw new CurrencyProviderUnavailableException("Live conversion data is unavailable.", ex);
        }
    }

    private static decimal? TryGetDecimal(JsonElement root, string[] candidateNames)
    {
        foreach (var name in candidateNames)
        {
            if (root.TryGetProperty(name, out var el))
            {
                if (el.ValueKind == JsonValueKind.Number && el.TryGetDecimal(out var dec))
                    return dec;

                if (el.ValueKind == JsonValueKind.String && decimal.TryParse(el.GetString(), System.Globalization.NumberStyles.Any, System.Globalization.CultureInfo.InvariantCulture, out var dec2))
                    return dec2;
            }
        }

        return null;
    }

    private static string? TryGetString(JsonElement root, string[] candidateNames)
    {
        foreach (var name in candidateNames)
        {
            if (root.TryGetProperty(name, out var el) && el.ValueKind == JsonValueKind.String)
                return el.GetString();
        }

        return null;
    }
}
