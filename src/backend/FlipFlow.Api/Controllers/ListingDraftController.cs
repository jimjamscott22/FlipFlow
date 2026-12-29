using FlipFlow.Application.Abstractions.Content;
using FlipFlow.Application.Contracts.Content;
using Microsoft.AspNetCore.Mvc;

namespace FlipFlow.Api.Controllers;

[ApiController]
[Route("api/items/{itemId:guid}/draft")]
public sealed class ListingDraftController(IListingDraftService drafts) : ControllerBase
{
    [HttpPost("generate")]
    public async Task<ActionResult<ListingDraftDto>> Generate(Guid itemId, CancellationToken cancellationToken)
    {
        var draft = await drafts.GenerateAsync(itemId, cancellationToken);
        return CreatedAtAction(nameof(Get), new { itemId }, draft);
    }

    [HttpGet]
    public async Task<ActionResult<ListingDraftDto>> Get(Guid itemId, CancellationToken cancellationToken)
    {
        return Ok(await drafts.GetAsync(itemId, cancellationToken));
    }

    [HttpPut]
    public async Task<ActionResult<ListingDraftDto>> Update(
        Guid itemId, [FromBody] DraftContent content, CancellationToken cancellationToken)
    {
        return Ok(await drafts.UpdateAsync(itemId, content, cancellationToken));
    }

    [HttpPost("apply")]
    public async Task<IActionResult> Apply(Guid itemId, CancellationToken cancellationToken)
    {
        await drafts.ApplyAsync(itemId, cancellationToken);
        return NoContent();
    }
}
