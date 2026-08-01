using OuterloopLabApi.Cosmos.Models;

namespace OuterloopLabApi.Services;

public interface IConversionService
{
    Task<ConversionAuditRecord> CreateConversionAsync(string fromCurrency, string toCurrency, decimal amount, CancellationToken cancellationToken);
    Task<ConversionAuditRecord?> GetConversionAsync(string auditId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversionAuditRecord>> ListRecentConversionsAsync(int limit, CancellationToken cancellationToken);
}
