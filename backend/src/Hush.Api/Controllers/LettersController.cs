using Hush.Application.Letters.Commands.AddReaction;
using Hush.Application.Letters.Commands.DeleteLetter;
using Hush.Application.Letters.Commands.SubmitLetter;
using Hush.Application.Letters.DTOs;
using Hush.Application.Letters.Queries.GetPublishedLetterById;
using Hush.Application.Letters.Queries.GetPublishedLetters;
using MediatR;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Hush.Api.Controllers;

[ApiController]
[Route("api/letters")]
public sealed class LettersController(ISender mediator) : ControllerBase
{
    public const string DeletionTokenHeader = "X-Deletion-Token";

    /// <summary>
    /// Submit an anonymous letter. Passes through local PII detection and Ollama + Gemma moderation.
    /// </summary>
    [HttpPost]
    [EnableRateLimiting("letter-submission")]
    [ProducesResponseType<SubmitLetterResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<SubmitLetterResponse>(StatusCodes.Status202Accepted)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<SubmitLetterResponse>> SubmitLetter(
        [FromBody] SubmitLetterRequest request,
        CancellationToken cancellationToken)
    {
        var result = await mediator.Send(
            new SubmitLetterCommand(request.Title, request.Content, request.Mood, request.Theme),
            cancellationToken);

        return result.Outcome == "published"
            ? CreatedAtAction(nameof(GetLetterById), new { id = result.Id }, result)
            : Accepted(result);
    }

    /// <summary>
    /// Retrieve published, non-expired anonymous letters. Supports theme filtering and pagination.
    /// </summary>
    [HttpGet]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<PagedLettersResponse>(StatusCodes.Status200OK)]
    public async Task<ActionResult<PagedLettersResponse>> GetLetters(
        [FromQuery] string? theme = null,
        [FromQuery] int page = 1,
        [FromQuery] int pageSize = 12,
        CancellationToken cancellationToken = default)
    {
        var result = await mediator.Send(new GetPublishedLettersQuery(theme, page, pageSize), cancellationToken);
        return Ok(result);
    }

    /// <summary>
    /// Retrieve a single published, non-expired anonymous letter by ID.
    /// </summary>
    [HttpGet("{id:guid}")]
    [EnableRateLimiting("public-read")]
    [ProducesResponseType<LetterSummaryDto>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<LetterSummaryDto>> GetLetterById(
        Guid id,
        CancellationToken cancellationToken)
    {
        var letter = await mediator.Send(new GetPublishedLetterByIdQuery(id), cancellationToken);
        return letter is null ? NotFound() : Ok(letter);
    }

    /// <summary>
    /// Leave a gentle, non-numeric acknowledgment reaction on a published letter.
    /// </summary>
    [HttpPost("{id:guid}/reactions")]
    [EnableRateLimiting("reactions")]
    [ProducesResponseType<AddReactionResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType(StatusCodes.Status429TooManyRequests)]
    public async Task<ActionResult<AddReactionResponse>> AddReaction(
        Guid id,
        [FromBody] AddReactionRequest request,
        CancellationToken cancellationToken)
    {
        var response = await mediator.Send(new AddReactionCommand(id, request.ReactionType), cancellationToken);
        return response is null ? NotFound() : StatusCode(StatusCodes.Status201Created, response);
    }

    /// <summary>
    /// Delete a letter using the anonymous one-time deletion token returned on submission (via X-Deletion-Token header).
    /// </summary>
    [HttpDelete("{id:guid}")]
    [EnableRateLimiting("letter-delete")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteLetter(
        Guid id,
        [FromHeader(Name = DeletionTokenHeader)] string? deletionToken,
        CancellationToken cancellationToken)
    {
        if (string.IsNullOrWhiteSpace(deletionToken))
        {
            return Unauthorized(new ProblemDetails
            {
                Title = "Deletion token required",
                Detail = "A valid X-Deletion-Token header is required to delete a letter.",
                Status = StatusCodes.Status401Unauthorized
            });
        }

        var status = await mediator.Send(new DeleteLetterCommand(id, deletionToken), cancellationToken);
        // Return 404 uniformly for both unknown IDs and mismatched tokens to prevent UUID existence enumeration.
        return status == DeleteLetterStatus.Deleted ? NoContent() : NotFound();
    }
}
