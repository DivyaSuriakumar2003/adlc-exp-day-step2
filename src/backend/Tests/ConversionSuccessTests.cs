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
        Assert.Equal("Frankfurter", persisted.providerName);
        Assert.Equal("https://api.frankfurter.dev", persisted.providerBaseUrl);
        Assert.Equal("/v2/rate/USD/EUR", persisted.providerEndpoint);
        Assert.NotEqual(default, persisted.providerResponseTimestamp);

        Assert.InRange(persisted.executedAtUtc, before, after);
        Assert.StartsWith("conv_", persisted.auditId, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public async Task CreateConversion_GeneratesUniqueAuditIdsForRapidRequests()
    {
        var provider = new StubProvider(rate: 1.00m, providerDate: "2026-07-31", rawJson: "{\"rate\":1.0}");
        var createdIds = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        var repository = new StubRepository(record => createdIds.Add(record.auditId));

        var service = new ConversionService(provider, repository);

        for (var i = 0; i < 25; i++)
        {
            await service.CreateConversionAsync("USD", "EUR", 1.00m, CancellationToken.None);
        }

        Assert.Equal(25, createdIds.Count);
    }

    [Fact]
    public async Task ListRecentConversions_ReturnsNewestEntriesFirst()
    {
        var repository = new StubRepository();
        repository.Records = new[]
        {
            new ConversionAuditRecord { auditId = "older", executedAtUtc = DateTime.UtcNow.AddMinutes(-5) },
            new ConversionAuditRecord { auditId = "newer", executedAtUtc = DateTime.UtcNow.AddMinutes(-1) }
        };

        var service = new ConversionService(new StubProvider(1.0m, "2026-07-31", "{\"rate\":1.0}"), repository);

        var recent = await service.ListRecentConversionsAsync(10, CancellationToken.None);

        Assert.Collection(recent,
            record => Assert.Equal("newer", record.auditId),
            record => Assert.Equal("older", record.auditId));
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
                ProviderRawJson = _rawJson,
                ProviderName = "Frankfurter",
                ProviderBaseUrl = "https://api.frankfurter.dev",
                ProviderEndpoint = "/v2/rate/USD/EUR",
                ProviderResponseTimestamp = DateTime.UtcNow
            });
        }
    }

    private sealed class StubRepository : IAuditRepository
    {
        private readonly Action<ConversionAuditRecord>? _onCreate;
        public IReadOnlyList<ConversionAuditRecord> Records { get; set; } = Array.Empty<ConversionAuditRecord>();

        public StubRepository()
        {
        }

        public StubRepository(Action<ConversionAuditRecord> onCreate)
        {
            _onCreate = onCreate;
        }

        public Task<string> CreateAsync(ConversionAuditRecord record, CancellationToken cancellationToken)
        {
            _onCreate?.Invoke(record);
            return Task.FromResult(record.auditId);
        }

        public Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
            => Task.FromResult<ConversionAuditRecord?>(null);

        public Task<IReadOnlyList<ConversionAuditRecord>> ListRecentAsync(int limit, CancellationToken cancellationToken)
            => Task.FromResult(Records.OrderByDescending(record => record.executedAtUtc).Take(limit).ToList());
    }
}
