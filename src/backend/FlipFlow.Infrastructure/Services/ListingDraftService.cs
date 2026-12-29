using System.Text.Json;
using FlipFlow.Application.Abstractions.Common;
using FlipFlow.Application.Abstractions.Content;
using FlipFlow.Application.Contracts.Content;
using FlipFlow.Domain.Entities;
using FlipFlow.Infrastructure.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;

namespace FlipFlow.Infrastructure.Services;

public sealed class ListingDraftService(
    AppDbContext dbContext,
    IListingContentGenerator generator,
    IValidator<DraftContent> validator,
    IClock clock) : IListingDraftService
{
    public async Task<ListingDraftDto> GenerateAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await dbContext.Items.AsNoTracking().SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken)
            ?? throw new KeyNotFoundException("The requested item could not be found.");
        var content = await generator.GenerateAsync(item, cancellationToken);
        await validator.ValidateAndThrowAsync(content, cancellationToken);

        var draft = new ListingDraft
        {
            ItemId = itemId,
            IsAiGenerated = content.IsAiGenerated,
            GeneratedAtUtc = clock.UtcNow
        };
        SetContent(draft, content);

        dbContext.ListingDrafts.Add(draft);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(draft);
    }

    public async Task<ListingDraftDto> GetAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        return Map(await GetLatestAsync(itemId, cancellationToken));
    }

    public async Task<ListingDraftDto> UpdateAsync(
        Guid itemId, DraftContent content, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(content, cancellationToken);

        var draft = await GetLatestAsync(itemId, cancellationToken);
        SetContent(draft, content);
        await dbContext.SaveChangesAsync(cancellationToken);
        return Map(draft);
    }

    public async Task ApplyAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var draft = await GetLatestAsync(itemId, cancellationToken);
        var item = await dbContext.Items.SingleOrDefaultAsync(x => x.Id == itemId, cancellationToken)
            ?? throw new KeyNotFoundException("The requested item could not be found.");
        var content = Map(draft);
        await validator.ValidateAndThrowAsync(content, cancellationToken);

        item.Title = content.Title;
        item.Description = content.Description;
        item.Brand = content.Brand;
        item.Model = content.Model;
        item.Category = content.Category;
        item.ConditionNotes = content.ConditionNotes;
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    private async Task<ListingDraft> GetLatestAsync(Guid itemId, CancellationToken cancellationToken)
    {
        return await dbContext.ListingDrafts
            .Where(x => x.ItemId == itemId)
            .OrderByDescending(x => x.CreatedAtUtc)
            .ThenByDescending(x => x.Id)
            .FirstOrDefaultAsync(cancellationToken)
            ?? throw new KeyNotFoundException("No listing draft was found for this item.");
    }

    private static void SetContent(ListingDraft draft, DraftContent content)
    {
        draft.Title = content.Title.Trim();
        draft.Description = content.Description?.Trim() ?? string.Empty;
        draft.Brand = content.Brand?.Trim() ?? string.Empty;
        draft.Model = content.Model?.Trim() ?? string.Empty;
        draft.Category = content.Category?.Trim() ?? string.Empty;
        draft.ConditionNotes = content.ConditionNotes?.Trim() ?? string.Empty;
        draft.MissingInfoJson = JsonSerializer.Serialize(content.MissingInfo.Select(value => value.Trim()));
    }

    private static ListingDraftDto Map(ListingDraft draft) => new()
    {
        Id = draft.Id,
        Title = draft.Title,
        Description = draft.Description,
        Brand = draft.Brand,
        Model = draft.Model,
        Category = draft.Category,
        ConditionNotes = draft.ConditionNotes,
        MissingInfo = JsonSerializer.Deserialize<string[]>(draft.MissingInfoJson) ?? [],
        IsAiGenerated = draft.IsAiGenerated,
        GeneratedAtUtc = draft.GeneratedAtUtc
    };
}
