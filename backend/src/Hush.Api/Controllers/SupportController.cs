using Hush.Application.Common.Interfaces;
using Hush.Application.Common.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hush.Api.Controllers;

[ApiController]
[Route("api/support")]
public sealed class SupportController(ISupportResourceCatalogue catalogue) : ControllerBase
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
}
