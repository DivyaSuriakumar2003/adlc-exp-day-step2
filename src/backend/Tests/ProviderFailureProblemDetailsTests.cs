using Microsoft.AspNetCore.Mvc;
using Moq;
using OuterloopLabApi.Cosmos.Models;
using OuterloopLabApi.Controllers;
using OuterloopLabApi.Providers;
using OuterloopLabApi.Services;
using Xunit;

namespace Tests;

public sealed class ProviderFailureProblemDetailsTests
{
    [Fact]
    public async Task Create_Returns503ProblemDetails_WhenProviderIsUnavailable()
    {
        var service = new Mock<IConversionService>();
        service
            .Setup(s => s.CreateConversionAsync("USD", "EUR", 100.00m, It.IsAny<CancellationToken>()))
            .ThrowsAsync(new CurrencyProviderUnavailableException("unavailable"));

        var controller = new CurrencyConversionsController(service.Object);
        var request = new CreateConversionRequest { Amount = 100.00m, FromCurrency = "USD", ToCurrency = "EUR" };

        var result = await controller.Create(request, CancellationToken.None);

        var objectResult = Assert.IsType<ObjectResult>(result.Result);
        Assert.Equal(503, objectResult.StatusCode);
        var pd = Assert.IsType<ProblemDetails>(objectResult.Value);
        Assert.Equal("Live conversion unavailable", pd.Title);
    }
}
