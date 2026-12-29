using FlipFlow.Application.Abstractions.Content;
using FlipFlow.Application.Contracts.Content;
using FlipFlow.Domain.Entities;

namespace FlipFlow.Infrastructure.Services;

public sealed class TemplateListingContentGenerator : IListingContentGenerator
{
    public Task<GeneratedListingContentDto> GenerateAsync(Item item, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();

        var description = string.IsNullOrWhiteSpace(item.Description)
            ? $"Condition: {item.Condition}."
            : item.Description;

        return Task.FromResult(new GeneratedListingContentDto
        {
            Title = item.Title,
            Description = description,
            Brand = item.Brand,
            Model = item.Model,
            Category = item.Category,
            ConditionNotes = item.ConditionNotes
        });
    }
}
