using Azure.Core;
using Microsoft.Azure.Cosmos;
using OuterloopLabApi;

namespace OuterloopLabApi.Cosmos;

public sealed class CosmosClientProvider
{
    private readonly OuterloopLabApiOptions _options;
    private readonly CosmosClient _client;

    public CosmosClientProvider(OuterloopLabApiOptions options, TokenCredential tokenCredential)
    {
        _options = options;
        _client = new CosmosClient(_options.CosmosDbUri, tokenCredential);
    }

    public Container GetContainer() =>
        _client.GetContainer(_options.CosmosDbDatabase, _options.CosmosDbContainer);
}
