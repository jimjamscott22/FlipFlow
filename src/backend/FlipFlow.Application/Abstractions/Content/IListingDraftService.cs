using FlipFlow.Application.Contracts.Content;

namespace FlipFlow.Application.Abstractions.Content;

public interface IListingDraftService
{
    Task<ListingDraftDto> GenerateAsync(Guid itemId, CancellationToken cancellationToken = default);
    Task<ListingDraftDto> GetAsync(Guid itemId, CancellationToken cancellationToken = default);
    Task<ListingDraftDto> UpdateAsync(Guid itemId, DraftContent content, CancellationToken cancellationToken = default);
    Task ApplyAsync(Guid itemId, CancellationToken cancellationToken = default);
}
