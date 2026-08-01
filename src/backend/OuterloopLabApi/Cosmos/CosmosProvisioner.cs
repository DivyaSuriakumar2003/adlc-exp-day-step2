using System.Threading;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.CosmosDB;
using Azure.ResourceManager.CosmosDB.Models;
using Microsoft.Azure.Cosmos;
using Microsoft.Extensions.Logging;

namespace OuterloopLabApi.Cosmos;

public sealed class CosmosProvisioner
{
    private readonly OuterloopLabApiOptions _options;
    private readonly TokenCredential _tokenCredential;
    private readonly ILogger<CosmosProvisioner> _logger;

    public CosmosProvisioner(
        OuterloopLabApiOptions options,
        TokenCredential tokenCredential,
        ILogger<CosmosProvisioner> logger)
    {
        _options = options;
        _tokenCredential = tokenCredential;
        _logger = logger;
    }

    public async Task ProvisionAsync(CancellationToken cancellationToken)
    {
        // Control-plane: best effort. If ARM fails due to RBAC/subscription issues, continue to data-plane.
        await TryProvisionViaArmAsync(cancellationToken);

        // Data-plane: must succeed or startup fails.
        await EnsureDatabaseAndContainerAsync(cancellationToken);
    }

    private async Task TryProvisionViaArmAsync(CancellationToken cancellationToken)
    {
        try
        {
            var subscriptionId = Environment.GetEnvironmentVariable("AZURE_SUBSCRIPTION_ID");
            if (string.IsNullOrWhiteSpace(subscriptionId))
                return;

            var armClient = new ArmClient(_tokenCredential, subscriptionId);
            var subscription = await armClient.GetDefaultSubscriptionAsync(cancellationToken);
            var resourceGroup = await subscription
                .GetResourceGroups()
                .GetAsync(_options.CosmosDbResourceGroup, cancellationToken);

            var account = resourceGroup.Value
                .GetCosmosDBAccounts()
                .Get(_options.CosmosDbAccountName);

            var sqlDatabases = account.GetCosmosDBSqlDatabases();
            var databaseData = new CosmosDBSqlDatabaseData(new AzureLocation(_options.CosmosDbRegion));
            await sqlDatabases.CreateOrUpdateAsync(WaitUntil.Completed, _options.CosmosDbDatabase, databaseData, cancellationToken);

            var databaseResource = await sqlDatabases.GetAsync(_options.CosmosDbDatabase, cancellationToken);
            var containers = databaseResource.Value.GetCosmosDBSqlContainers();
            var containerData = new CosmosDBSqlContainerData
            {
                Resource = new CosmosDBSqlContainerResourceInfo
                {
                    Id = _options.CosmosDbContainer,
                    PartitionKey = new CosmosDBSqlContainerPartitionKey { Paths = { "/auditType" }, Kind = CosmosDBPartitionKind.Hash }
                }
            };

            await containers.CreateOrUpdateAsync(WaitUntil.Completed, _options.CosmosDbContainer, containerData, cancellationToken);
        }
        catch (Exception ex)
        {
            _logger.LogWarning(ex, "Cosmos ARM provisioning failed; continuing with data-plane provisioning.");
        }
    }

    private async Task EnsureDatabaseAndContainerAsync(CancellationToken cancellationToken)
    {
        var cosmosClient = new CosmosClient(_options.CosmosDbUri, _tokenCredential);

        for (var attempt = 1; attempt <= 5; attempt++)
        {
            try
            {
                var dbResponse = await cosmosClient.CreateDatabaseIfNotExistsAsync(
                    _options.CosmosDbDatabase,
                    cancellationToken: cancellationToken);

                var containerProperties = new ContainerProperties(
                    _options.CosmosDbContainer,
                    "/auditType");
                containerProperties.DefaultTimeToLive = -1;

                await dbResponse.Database.CreateContainerIfNotExistsAsync(
                    containerProperties,
                    throughput: 400,
                    cancellationToken: cancellationToken);
                return;
            }
            catch (Exception ex) when (attempt < 5)
            {
                _logger.LogWarning(ex, "Cosmos data-plane provisioning failed on attempt {Attempt}; retrying.", attempt);
                await Task.Delay(TimeSpan.FromSeconds(2), cancellationToken);
            }
        }
    }
}
