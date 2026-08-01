using Microsoft.Azure.Cosmos;
using OuterloopLabApi.Cosmos;
using OuterloopLabApi.Cosmos.Models;

namespace OuterloopLabApi.Repositories;

public sealed class CosmosAuditRepository : IAuditRepository
{
    private readonly CosmosClientProvider _cosmos;

    public CosmosAuditRepository(CosmosClientProvider cosmos)
    {
        _cosmos = cosmos;
    }

    public async Task<string> CreateAsync(ConversionAuditRecord record, CancellationToken cancellationToken)
    {
        var container = _cosmos.GetContainer();
        await container.CreateItemAsync(record, new PartitionKey(record.auditType), cancellationToken: cancellationToken);
        return record.auditId;
    }

    public async Task<ConversionAuditRecord?> GetByIdAsync(string auditId, CancellationToken cancellationToken)
    {
        var container = _cosmos.GetContainer();
        try
        {
            var response = await container.ReadItemAsync<ConversionAuditRecord>(auditId, new PartitionKey("conversion"), cancellationToken: cancellationToken);
            return response.Resource;
        }
        catch (CosmosException ex) when (ex.StatusCode == System.Net.HttpStatusCode.NotFound)
        {
            return null;
        }
    }

    public async Task<IReadOnlyList<ConversionAuditRecord>> ListRecentAsync(int limit, CancellationToken cancellationToken)
    {
        var container = _cosmos.GetContainer();
        var query = new QueryDefinition("SELECT TOP @limit * FROM c WHERE c.auditType = 'conversion' ORDER BY c.executedAtUtc DESC").WithParameter("@limit", limit);

        var results = new List<ConversionAuditRecord>();
        using var feed = container.GetItemQueryIterator<ConversionAuditRecord>(query, requestOptions: new QueryRequestOptions { MaxItemCount = limit });

        while (feed.HasMoreResults)
        {
            var page = await feed.ReadNextAsync(cancellationToken);
            results.AddRange(page);
            if (results.Count >= limit)
                break;
        }

        return results;
    }
}
