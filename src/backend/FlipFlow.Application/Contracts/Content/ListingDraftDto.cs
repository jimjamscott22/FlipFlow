namespace FlipFlow.Application.Contracts.Content;

public sealed class ListingDraftDto : DraftContent
{
    public Guid Id { get; init; }
    public bool IsAiGenerated { get; init; }
    public DateTimeOffset? GeneratedAtUtc { get; init; }
}
