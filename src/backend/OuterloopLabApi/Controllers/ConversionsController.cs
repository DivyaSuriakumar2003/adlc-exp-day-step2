using Microsoft.AspNetCore.Mvc;
using OuterloopLabApi.Cosmos.Models;
using OuterloopLabApi.Providers;
using OuterloopLabApi.Services;

namespace OuterloopLabApi.Controllers;

[ApiController]
[Route("api/conversions")]
public sealed class CurrencyConversionsController : ControllerBase
{
    private readonly IConversionService _conversionService;

    public CurrencyConversionsController(IConversionService conversionService)
    {
        _conversionService = conversionService;
    }

    [HttpPost]
    public async Task<ActionResult<CreateConversionResponse>> Create([FromBody] CreateConversionRequest request, CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(request.FromCurrency) || string.IsNullOrWhiteSpace(request.ToCurrency))
            return BadRequest(new ProblemDetails { Title = "Invalid request", Detail = "fromCurrency and toCurrency are required." });

        if (request.Amount <= 0)
            return BadRequest(new ProblemDetails { Title = "Invalid request", Detail = "amount must be > 0." });

        var from = request.FromCurrency.Trim().ToUpperInvariant();
        var to = request.ToCurrency.Trim().ToUpperInvariant();

        try
        {
            var record = await _conversionService.CreateConversionAsync(from, to, request.Amount, cancellationToken);
            return Ok(ToCreateResponse(record));
        }
        catch (CurrencyProviderUnavailableException)
        {
            return StatusCode(503, new ProblemDetails
            {
                Title = "Live conversion unavailable",
                Detail = "Live conversion data is unavailable. Try again later."
            });
        }
        catch (CurrencyProviderPayloadException)
        {
            return StatusCode(503, new ProblemDetails
            {
                Title = "Live conversion unavailable",
                Detail = "Live conversion data is unavailable."
            });
        }
    }

    [HttpGet("{auditId}")]
    public async Task<ActionResult<GetConversionResponse>> GetById([FromRoute] string auditId, CancellationToken cancellationToken)
    {
        var record = await _conversionService.GetConversionAsync(auditId, cancellationToken);
        if (record is null)
            return NotFound(new ProblemDetails { Title = "Conversion not found", Detail = "No audit record exists for the provided auditId." });

        return Ok(ToGetResponse(record));
    }

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<GetConversionResponse>>> ListRecent([FromQuery] int limit = 10, CancellationToken cancellationToken = default)
    {
        limit = Math.Clamp(limit, 1, 50);
        var records = await _conversionService.ListRecentConversionsAsync(limit, cancellationToken);
        var response = records.Select(ToGetResponse).ToList();
        return Ok(response);
    }

    private static CreateConversionResponse ToCreateResponse(ConversionAuditRecord r) => new()
    {
        auditId = r.auditId,
        convertedAmount = r.convertedAmount,
        rate = r.appliedRate,
        providerDate = r.providerDate,
        executedAtUtc = r.executedAtUtc
    };

    private static GetConversionResponse ToGetResponse(ConversionAuditRecord r) => new()
    {
        auditId = r.auditId,
        amount = r.sourceAmount,
        fromCurrency = r.sourceCurrency,
        toCurrency = r.targetCurrency,
        rate = r.appliedRate,
        convertedAmount = r.convertedAmount,
        providerDate = r.providerDate,
        executedAtUtc = r.executedAtUtc,
        providerRawJson = r.providerRawJson
    };
}
