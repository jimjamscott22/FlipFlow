using FlipFlow.Application.Abstractions.Common;
using FluentValidation;
using FluentValidation.Results;
using SixLabors.ImageSharp;
using SixLabors.ImageSharp.Formats;
using SixLabors.ImageSharp.Formats.Jpeg;
using SixLabors.ImageSharp.Formats.Png;
using SixLabors.ImageSharp.Formats.Webp;
using SixLabors.ImageSharp.Processing;

namespace FlipFlow.Infrastructure.Files;

public sealed class ImageSharpImageProcessor : IImageProcessor
{
    public const int DisplayMaxEdge = 2048;
    public const int ModelMaxEdge = 1024;

    // Only the three formats we accept are registered. Every other decoder (GIF, TIFF, BMP, ...) is
    // unreachable, which keeps the attack surface small. Pinned to ImageSharp 3.1.x on purpose:
    // 3.2 and later need a paid licence key to build in Release.
    private static readonly DecoderOptions Options = new()
    {
        Configuration = new Configuration(
            new JpegConfigurationModule(),
            new PngConfigurationModule(),
            new WebpConfigurationModule())
    };

    // Guards against decompression bombs: a tiny file can declare an enormous canvas.
    private const long MaxPixels = 120_000_000;

    public async Task<ProcessedImage> ProcessAsync(Stream source, CancellationToken cancellationToken = default)
    {
        var buffer = new MemoryStream();
        await source.CopyToAsync(buffer, cancellationToken);
        buffer.Position = 0;

        // Detection reads the file header (magic bytes), so a renamed .exe or text file is rejected here.
        IImageFormat? format;
        try
        {
            format = await Image.DetectFormatAsync(Options, buffer, cancellationToken);
        }
        catch (UnknownImageFormatException)
        {
            format = null;
        }

        if (format is not (JpegFormat or PngFormat or WebpFormat))
        {
            throw Invalid("Only JPG, PNG, and WEBP images are supported. (HEIC photos: set the phone camera to 'Most Compatible'.)");
        }

        buffer.Position = 0;
        ImageInfo info;
        try
        {
            info = await Image.IdentifyAsync(Options, buffer, cancellationToken);
        }
        catch (Exception exception) when (exception is InvalidImageContentException or UnknownImageFormatException or NotSupportedException)
        {
            throw Invalid("That file could not be read as an image.");
        }

        if ((long)info.Width * info.Height > MaxPixels)
        {
            throw Invalid("That image is too large to process.");
        }

        buffer.Position = 0;
        try
        {
            using var image = await Image.LoadAsync(Options, buffer, cancellationToken);

            image.Mutate(x => x.AutoOrient());

            // AutoOrient resets the orientation tag; drop everything else (GPS, device, timestamps).
            image.Metadata.ExifProfile = null;
            image.Metadata.XmpProfile = null;
            image.Metadata.IptcProfile = null;

            // JPEG has no alpha: flatten transparent PNG/WEBP onto white.
            image.Mutate(x => x.BackgroundColor(Color.White));

            var display = Encode(image, DisplayMaxEdge, 85, out var width, out var height);
            var model = Encode(image, ModelMaxEdge, 80, out _, out _);

            return new ProcessedImage(display, model, width, height);
        }
        catch (Exception exception) when (exception is InvalidImageContentException or UnknownImageFormatException or NotSupportedException)
        {
            throw Invalid("That file could not be read as an image.");
        }
    }

    private static byte[] Encode(Image image, int maxEdge, int quality, out int width, out int height)
    {
        using var copy = image.Clone(x =>
        {
            if (Math.Max(image.Width, image.Height) > maxEdge)
            {
                x.Resize(new ResizeOptions { Mode = ResizeMode.Max, Size = new Size(maxEdge, maxEdge) });
            }
        });

        width = copy.Width;
        height = copy.Height;

        using var output = new MemoryStream();
        copy.Save(output, new JpegEncoder { Quality = quality });
        return output.ToArray();
    }

    private static ValidationException Invalid(string message) =>
        new([new ValidationFailure("file", message)]);
}
