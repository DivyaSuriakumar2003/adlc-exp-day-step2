using System.Globalization;
using OuterloopLabApi.Cosmos.Models;
using OuterloopLabApi.Providers;
using OuterloopLabApi.Repositories;

namespace OuterloopLabApi.Services;

public sealed class ConversionService : IConversionService
{
    private readonly ICurrencyConversionProvider _provider;
    private readonly IAuditRepository _auditRepository;

    public ConversionService(ICurrencyConversionProvider provider, IAuditRepository auditRepository)
    {
        _provider = provider;
        _auditRepository = auditRepository;
    }

    public async Task<ConversionAuditRecord> CreateConversionAsync(string fromCurrency, string toCurrency, decimal amount, CancellationToken cancellationToken)
    {
        var executedAtUtc = DateTime.UtcNow;
        var rateResult = await _provider.GetRateAsync(fromCurrency, toCurrency, cancellationToken);

        var convertedAmount = amount * rateResult.Rate;
        var auditId = BuildAuditId(executedAtUtc, fromCurrency, toCurrency);

        var record = new ConversionAuditRecord
        {
            auditId = auditId,
            sourceAmount = amount,
            sourceCurrency = fromCurrency,
            targetCurrency = toCurrency,
            appliedRate = rateResult.Rate,
            convertedAmount = convertedAmount,
            providerDate = rateResult.ProviderDate,
            providerRawJson = rateResult.ProviderRawJson,
            providerName = rateResult.ProviderName,
            providerBaseUrl = rateResult.ProviderBaseUrl,
            providerEndpoint = rateResult.ProviderEndpoint,
            providerResponseTimestamp = rateResult.ProviderResponseTimestamp,
            executedAtUtc = executedAtUtc
        };

        await _auditRepository.CreateAsync(record, cancellationToken);
        return record;
    }

    public Task<ConversionAuditRecord?> GetConversionAsync(string auditId, CancellationToken cancellationToken)
    {
        return _auditRepository.GetByIdAsync(auditId, cancellationToken);
    }

    public Task<IReadOnlyList<ConversionAuditRecord>> ListRecentConversionsAsync(int limit, CancellationToken cancellationToken)
    {
        return _auditRepository.ListRecentAsync(limit, cancellationToken);
    }

    private static string BuildAuditId(DateTime executedAtUtc, string fromCurrency, string toCurrency)
    {
        var ts = executedAtUtc.ToString("yyyyMMdd_HHmmssfff", CultureInfo.InvariantCulture).ToLowerInvariant();
        var suffix = Guid.NewGuid().ToString("N", CultureInfo.InvariantCulture)[..8];
        return $"conv_{ts}_{fromCurrency.ToLowerInvariant()}_{toCurrency.ToLowerInvariant()}_{suffix}";
    }
}
