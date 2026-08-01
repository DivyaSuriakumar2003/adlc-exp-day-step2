using OuterloopLabApi.Cosmos.Models;

namespace OuterloopLabApi.Repositories;

public interface IAuditRepository
{
    Task<string> CreateAsync(ConversionAuditRecord record, CancellationToken cancellationToken);
    Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken);
    Task<IReadOnlyList<ConversionAuditRecord>> ListRecentAsync(int limit, CancellationToken cancellationToken);
}
