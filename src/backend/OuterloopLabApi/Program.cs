using System.Globalization;
using Azure.Identity;
using Microsoft.AspNetCore.Mvc;
using OuterloopLabApi;
using OuterloopLabApi.Cosmos;
using OuterloopLabApi.Controllers;
using OuterloopLabApi.Providers;
using OuterloopLabApi.Repositories;
using OuterloopLabApi.Services;

var builder = WebApplication.CreateBuilder(args);

// Constraint: read configuration exclusively from runtime environment variables.
builder.Configuration.Sources.Clear();
builder.Configuration.AddEnvironmentVariables();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();

builder.Services.AddHttpClient();

builder.Services.AddSingleton<OuterloopLabApiOptions>(sp =>
{
    var options = OuterloopLabApiOptions.FromEnvironment();
    return options;
});

builder.Services.AddSingleton<Azure.Core.TokenCredential>(sp =>
{
    var options = sp.GetRequiredService<OuterloopLabApiOptions>();
    return new Azure.Identity.DefaultAzureCredential(new Azure.Identity.DefaultAzureCredentialOptions
    {
        ManagedIdentityClientId = options.AzureManagedIdentityClientId
    });
});

builder.Services.AddSingleton<CosmosClientProvider>();

builder.Services.AddSingleton<ICurrencyConversionProvider>(sp =>
{
    var options = sp.GetRequiredService<OuterloopLabApiOptions>();
    var httpClientFactory = sp.GetRequiredService<IHttpClientFactory>();
    return new FrankfurterCurrencyProvider(httpClientFactory, options.CurrencyApiBaseUrl);
});

builder.Services.AddSingleton<IAuditRepository, CosmosAuditRepository>();
builder.Services.AddSingleton<IConversionService, ConversionService>();
builder.Services.AddSingleton<CosmosProvisioner>();

var app = builder.Build();

// Constraint: provision Cosmos (control-plane best-effort, then data-plane create-if-not-exists) before serving.
using (var scope = app.Services.CreateScope())
{
    var provisioner = scope.ServiceProvider.GetRequiredService<CosmosProvisioner>();
    await provisioner.ProvisionAsync(app.Lifetime.ApplicationStopping);
}

app.MapControllers();

app.Run();
