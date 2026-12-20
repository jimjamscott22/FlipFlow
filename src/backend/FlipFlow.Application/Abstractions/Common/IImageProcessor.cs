namespace FlipFlow.Application.Abstractions.Common;

/// <summary>An image after normalisation: oriented, stripped of metadata, and re-encoded as JPEG.</summary>
public sealed record ProcessedImage(
    byte[] Display,
    byte[] ModelCopy,
    int Width,
    int Height);

public interface IImageProcessor
{
    /// <summary>
    /// Validates the content by its real bytes (not the declared type or file name), applies the EXIF
    /// orientation, strips all metadata (including GPS), and produces a display copy and a smaller
    /// copy for the vision model. Throws a FluentValidation ValidationException for non-images.
    /// </summary>
    Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken = default);
}
