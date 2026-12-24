using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Hush.Application.SupportChat;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hush.Api.Controllers;

[ApiController]
[Route("api/support")]
public sealed class SupportController(
    ISupportResourceCatalogue catalogue,
    ISender mediator) : ControllerBase
{
    /// <summary>
    /// Returns verified mental health support resources for the selected country code.
    /// Does not store or infer user identity or location.
    /// </summary>
    [HttpGet("resources")]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<SupportCatalogueResponse>(StatusCodes.Status200OK)]
    public ActionResult<SupportCatalogueResponse> GetResources([FromQuery] string? country = "GLOBAL")
        => Ok(catalogue.GetResources(country));

    [HttpGet("countries")]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<IReadOnlyList<CountryOptionDto>>(StatusCodes.Status200OK)]
    public ActionResult<IReadOnlyList<CountryOptionDto>> GetCountries()
        => Ok(catalogue.GetSupportedCountries());

    /// <summary>
    /// Stateless, anonymous local companion powered by Ollama + Gemma.
    /// Messages are never persisted or logged.
    /// </summary>
    [HttpPost("chat")]
    [EnableRateLimiting("support-chat")]
    [ProducesResponseType<SupportChatResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SupportChatResponse>> Chat(
        [FromBody] SupportChatRequest request,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(
            new SendSupportChatMessageCommand(request.Message, request.History),
            cancellationToken);
        return Ok(response);
    }
}
