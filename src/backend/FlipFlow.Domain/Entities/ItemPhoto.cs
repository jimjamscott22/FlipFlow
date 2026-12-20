using FlipFlow.Domain.Common;

namespace FlipFlow.Domain.Entities;

public sealed class ItemPhoto : AuditableEntity
{
    public Guid ItemId { get; set; }

    public string FileName { get; set; } = string.Empty;

    public string StoredFileName { get; set; } = string.Empty;

    public string RelativePath { get; set; } = string.Empty;

    public string ContentType { get; set; } = string.Empty;

    public long FileSizeBytes { get; set; }

    public int SortOrder { get; set; }

    public bool IsCover { get; set; }

    /// <summary>Smaller copy (max ~1024 px) for the vision model.</summary>
    public string ModelRelativePath { get; set; } = string.Empty;

    public int Width { get; set; }

    public int Height { get; set; }

    public Item? Item { get; set; }
}
