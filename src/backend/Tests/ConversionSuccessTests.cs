using OuterloopLabApi.Cosmos.Models;
using OuterloopLabApi.Providers;
using OuterloopLabApi.Repositories;
using OuterloopLabApi.Services;
using Xunit;

namespace Tests;

public sealed class ConversionSuccessTests
{
    [Fact]
    public async Task CreateConversion_ComputesConvertedAmountAndPersistsAuditRecord()
    {
        var provider = new StubProvider(rate: 0.92m, providerDate: "2026-07-31", rawJson: "{\"rate\":0.92}");
        ConversionAuditRecord? persisted = null;

        var repository = new StubRepository(record => persisted = record);

        var service = new ConversionService(provider, repository);

        var before = DateTime.UtcNow;
        var record = await service.CreateConversionAsync("USD", "EUR", 100.00m, CancellationToken.None);
        var after = DateTime.UtcNow;

        Assert.NotNull(persisted);
        Assert.Equal(record.auditId, persisted!.auditId);
        Assert.Equal("USD", persisted.sourceCurrency);
        Assert.Equal("EUR", persisted.targetCurrency);
        Assert.Equal(100.00m, persisted.sourceAmount);
        Assert.Equal(0.92m, persisted.appliedRate);
        Assert.Equal(92.00m, persisted.convertedAmount);
        Assert.Equal("2026-07-31", persisted.providerDate);

        Assert.InRange(persisted.executedAtUtc, before, after);
        Assert.StartsWith("conv_", persisted.auditId, StringComparison.OrdinalIgnoreCase);
    }

    private sealed class StubProvider : ICurrencyConversionProvider
    {
        private readonly decimal _rate;
        private readonly string _providerDate;
        private readonly string _rawJson;

        public StubProvider(decimal rate, string providerDate, string rawJson)
        {
            _rate = rate;
            _providerDate = providerDate;
            _rawJson = rawJson;
        }

        public Task<ProviderRateResult> GetRateAsync(string fromCurrency, string toCurrency, CancellationToken cancellationToken)
        {
            return Task.FromResult(new ProviderRateResult
            {
                Rate = _rate,
                ProviderDate = _providerDate,
                ProviderRawJson = _rawJson
            });
        }
    }

    private sealed class StubRepository : IAuditRepository
    {
        private readonly Action<ConversionAuditRecord> _onCreate;

        public StubRepository(Action<ConversionAuditRecord> onCreate)
        {
            _onCreate = onCreate;
        }

        public Task<string> CreateAsync(ConversionAuditRecord record, CancellationToken cancellationToken)
        {
            _onCreate(record);
            return Task.FromResult(record.auditId);
        }

        public Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
            => Task.FromResult<ConversionAuditRecord?>(null);

        public Task<IReadOnlyList<ConversionAuditRecord>> ListRecentAsync(int limit, CancellationToken cancellationToken)
            => Task.FromResult<IReadOnlyList<ConversionAuditRecord>>(Array.Empty<ConversionAuditRecord>());
    }
}
