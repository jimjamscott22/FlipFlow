using FlipFlow.Domain.Common;

namespace FlipFlow.Domain.Entities;

public sealed class ListingDraft : AuditableEntity
{
    public Guid ItemId { get; set; }

    public string Title { get; set; } = string.Empty;

    public string Description { get; set; } = string.Empty;

    public string Brand { get; set; } = string.Empty;

    public string Model { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string ConditionNotes { get; set; } = string.Empty;

    public string MissingInfoJson { get; set; } = "[]";

    public bool IsAiGenerated { get; set; }

    public DateTimeOffset? GeneratedAtUtc { get; set; }

    public Item? Item { get; set; }
}
