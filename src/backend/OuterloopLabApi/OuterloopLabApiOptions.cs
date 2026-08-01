using System;
using System.Globalization;

namespace OuterloopLabApi;

public sealed class OuterloopLabApiOptions
{
    public const string DefaultCurrencyApiBaseUrl = "https://api.frankfurter.dev";

    public string CosmosDbUri { get; init; } = string.Empty;
    public string CosmosDbDatabase { get; init; } = string.Empty;
    public string CosmosDbContainer { get; init; } = string.Empty;
    public string CosmosDbAccountName { get; init; } = string.Empty;
    public string CosmosDbResourceGroup { get; init; } = string.Empty;
    public string CosmosDbRegion { get; init; } = string.Empty;
    public string AzureManagedIdentityClientId { get; init; } = string.Empty;

    public string CurrencyApiBaseUrl { get; init; } = DefaultCurrencyApiBaseUrl;

    public static OuterloopLabApiOptions FromEnvironment()
    {
        string GetRequired(string key)
        {
            var value = Environment.GetEnvironmentVariable(key);
            if (string.IsNullOrWhiteSpace(value))
                throw new InvalidOperationException($"Missing required environment variable: {key}");
            return value;
        }

        // Constraint: exact keys from docs\CONTAINER_ENVIRONMENT_VARIABLES.md.
        return new OuterloopLabApiOptions
        {
            CosmosDbUri = GetRequired("COSMOS_DB_URI"),
            CosmosDbDatabase = GetRequired("COSMOS_DB_DATABASE"),
            CosmosDbContainer = GetRequired("COSMOS_DB_CONTAINER"),
            CosmosDbAccountName = GetRequired("COSMOS_DB_ACCOUNT_NAME"),
            CosmosDbResourceGroup = GetRequired("COSMOS_DB_RESOURCE_GROUP"),
            CosmosDbRegion = GetRequired("COSMOS_DB_REGION"),
            AzureManagedIdentityClientId = GetRequired("AZURE_MANAGED_IDENTITY_CLIENT_ID"),
            CurrencyApiBaseUrl = (Environment.GetEnvironmentVariable("CURRENCY_API_BASE_URL") ?? DefaultCurrencyApiBaseUrl).Trim()
        };
    }
}
