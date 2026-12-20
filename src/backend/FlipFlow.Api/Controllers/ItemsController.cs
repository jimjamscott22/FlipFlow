using FlipFlow.Application.Abstractions.Items;
using FlipFlow.Application.Contracts.Items;
using FluentValidation;
using Microsoft.AspNetCore.Mvc;

namespace FlipFlow.Api.Controllers;

[ApiController]
[Route("api/items")]
public sealed class ItemsController(IItemService itemService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyList<ItemSummaryDto>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyList<ItemSummaryDto>>> GetItems(CancellationToken cancellationToken)
    {
        var items = await itemService.GetItemsAsync(cancellationToken);

        return Ok(items);
    }

    [HttpGet("{itemId:guid}")]
    [ProducesResponseType(typeof(ItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemDetailDto>> GetItem(Guid itemId, CancellationToken cancellationToken)
    {
        var item = await itemService.GetItemAsync(itemId, cancellationToken);

        return Ok(item);
    }

    [HttpPost]
    [ProducesResponseType(typeof(ItemDetailDto), StatusCodes.Status201Created)]
    public async Task<ActionResult<ItemDetailDto>> CreateItem(
        [FromBody] SaveItemRequestDto request,
        CancellationToken cancellationToken)
    {
        var createdItem = await itemService.CreateItemAsync(request, cancellationToken);

        return CreatedAtAction(nameof(GetItem), new { itemId = createdItem.Id }, createdItem);
    }

    [HttpPut("{itemId:guid}")]
    [ProducesResponseType(typeof(ItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemDetailDto>> UpdateItem(
        Guid itemId,
        [FromBody] SaveItemRequestDto request,
        CancellationToken cancellationToken)
    {
        var updatedItem = await itemService.UpdateItemAsync(itemId, request, cancellationToken);

        return Ok(updatedItem);
    }

    [HttpDelete("{itemId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeleteItem(Guid itemId, CancellationToken cancellationToken)
    {
        await itemService.DeleteItemAsync(itemId, cancellationToken);

        return NoContent();
    }

    [HttpPost("{itemId:guid}/photos")]
    [RequestSizeLimit(30 * 1024 * 1024)]
    [ProducesResponseType(typeof(ItemPhotoDto), StatusCodes.Status201Created)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemPhotoDto>> UploadPhoto(
        Guid itemId,
        [FromForm] IFormFile? file,
        CancellationToken cancellationToken)
    {
        if (file is null || file.Length == 0)
        {
            throw new ValidationException([
                new FluentValidation.Results.ValidationFailure("file", "Select an image to upload.")
            ]);
        }

        if (file.Length > ItemPhotoUploadRules.MaxFileSizeBytes)
        {
            throw new ValidationException([
                new FluentValidation.Results.ValidationFailure("file", "Images must be 25 MB or smaller.")
            ]);
        }

        await using var fileStream = file.OpenReadStream();

        var photo = await itemService.AddPhotoAsync(
            itemId,
            fileStream,
            file.FileName,
            file.ContentType,
            cancellationToken);

        return CreatedAtAction(nameof(GetItem), new { itemId }, photo);
    }

    [HttpDelete("{itemId:guid}/photos/{photoId:guid}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> DeletePhoto(Guid itemId, Guid photoId, CancellationToken cancellationToken)
    {
        await itemService.DeletePhotoAsync(itemId, photoId, cancellationToken);

        return NoContent();
    }

    [HttpPut("{itemId:guid}/photos/{photoId:guid}/cover")]
    [ProducesResponseType(typeof(ItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemDetailDto>> SetCoverPhoto(Guid itemId, Guid photoId, CancellationToken cancellationToken)
    {
        return Ok(await itemService.SetCoverPhotoAsync(itemId, photoId, cancellationToken));
    }

    [HttpPut("{itemId:guid}/photos/order")]
    [ProducesResponseType(typeof(ItemDetailDto), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<ActionResult<ItemDetailDto>> ReorderPhotos(
        Guid itemId,
        [FromBody] ReorderPhotosRequestDto request,
        CancellationToken cancellationToken)
    {
        return Ok(await itemService.ReorderPhotosAsync(itemId, request.PhotoIds, cancellationToken));
    }
}
