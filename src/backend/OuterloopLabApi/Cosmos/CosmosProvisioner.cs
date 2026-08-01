using System.Threading;
using Azure.Core;
using Azure.ResourceManager;
using Azure.ResourceManager.CosmosDB;
using Microsoft.Azure.Cosmos;

namespace OuterloopLabApi.Cosmos;

public sealed class CosmosProvisioner
{
    private readonly OuterloopLabApiOptions _options;
    private readonly TokenCredential _tokenCredential;
    private readonly CosmosClientProvider _cosmosClientProvider;

    public CosmosProvisioner(
        OuterloopLabApiOptions options,
        TokenCredential tokenCredential,
        CosmosClientProvider cosmosClientProvider)
    {
        _options = options;
        _tokenCredential = tokenCredential;
        _cosmosClientProvider = cosmosClientProvider;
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

            // CosmosDB management calls can differ slightly across SDK versions.
            // We attempt create/update using dynamic to keep this robust; failures are swallowed.
            dynamic accountDyn = account;

            // Attempt to create the SQL database.
            try
            {
                var sqlDatabases = accountDyn.GetCosmosDBSqlDatabases();
                dynamic dbData = Activator.CreateInstance(
                    Type.GetType("Azure.ResourceManager.CosmosDB.Models.CosmosDBSqlDatabaseData, Azure.ResourceManager.CosmosDB", throwOnError: false) ?? typeof(object),
                    new object[] { _options.CosmosDbDatabase });

                await sqlDatabases.CreateOrUpdateAsync(
                    WaitUntil.Completed,
                    _options.CosmosDbDatabase,
                    dbData,
                    cancellationToken);
            }
            catch
            {
                // best-effort only
            }

            // Attempt to create the SQL container.
            try
            {
                var sqlDatabases = accountDyn.GetCosmosDBSqlDatabases();
                var dbResource = await sqlDatabases.GetAsync(_options.CosmosDbDatabase, cancellationToken);
                dynamic dbDyn = dbResource.Value;

                var containers = dbDyn.GetCosmosDBSqlContainers();
                dynamic containerData = Activator.CreateInstance(
                    Type.GetType("Azure.ResourceManager.CosmosDB.Models.CosmosDBSqlContainerData, Azure.ResourceManager.CosmosDB", throwOnError: false) ?? typeof(object),
                    new object[] { _options.CosmosDbContainer });

                await containers.CreateOrUpdateAsync(
                    WaitUntil.Completed,
                    _options.CosmosDbContainer,
                    containerData,
                    cancellationToken);
            }
            catch
            {
                // best-effort only
            }
        }
        catch
        {
            // Best-effort: swallow all ARM provisioning failures.
        }
    }

    private async Task EnsureDatabaseAndContainerAsync(CancellationToken cancellationToken)
    {
        // Use the Cosmos SDK's create-if-not-exists with token auth.
        // CreateDatabaseIfNotExistsAsync and CreateContainerIfNotExistsAsync must be executed before startup.
        // We create a CosmosClient inside this method is fine and keeps startup deterministic.
        var cosmosClient = new CosmosClient(_options.CosmosDbUri, _tokenCredential);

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
    }
}
