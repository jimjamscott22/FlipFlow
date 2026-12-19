using FlipFlow.Infrastructure.Files;
using FluentValidation;
using SixLabors.ImageSharp;

namespace FlipFlow.Tests;

public sealed class ImageProcessorTests
{
    private readonly ImageSharpImageProcessor _processor = new();

    [Fact]
    public async Task Large_photos_are_downscaled_for_display_and_for_the_model()
    {
        using var source = TestImages.JpegWithExif(4000, 3000);

        var result = await _processor.ProcessAsync(source);

        Assert.Equal((2048, 1536), (result.Width, result.Height));
        using var model = Image.Load(result.ModelCopy);
        Assert.Equal((1024, 768), (model.Width, model.Height));
    }

    [Fact]
    public async Task Small_photos_are_not_upscaled()
    {
        using var source = TestImages.Png(300, 200);

        var result = await _processor.ProcessAsync(source);

        Assert.Equal((300, 200), (result.Width, result.Height));
    }

    [Fact]
    public async Task Exif_orientation_is_applied_to_the_pixels()
    {
        // Orientation 6 = "rotate 90 degrees clockwise to display": a 400x200 sensor image is shown 200x400.
        using var source = TestImages.JpegWithExif(400, 200, orientation: 6);

        var result = await _processor.ProcessAsync(source);

        Assert.Equal((200, 400), (result.Width, result.Height));
        using var stored = Image.Load(result.Display);
        Assert.Equal((200, 400), (stored.Width, stored.Height));
    }

    [Fact]
    public async Task Location_and_device_metadata_are_stripped_from_both_copies()
    {
        using var source = TestImages.JpegWithExif(800, 600);

        var result = await _processor.ProcessAsync(source);

        foreach (var bytes in new[] { result.Display, result.ModelCopy })
        {
            using var image = Image.Load(bytes);
            Assert.True(image.Metadata.ExifProfile is null || image.Metadata.ExifProfile.Values.Count == 0);
        }
    }

    [Fact]
    public async Task Non_images_with_image_like_names_are_rejected()
    {
        // The caller may claim image/jpeg and a .jpg name; only the bytes count.
        using var source = new MemoryStream("MZ this is really an executable, not a photo"u8.ToArray());

        await Assert.ThrowsAsync<ValidationException>(() => _processor.ProcessAsync(source));
    }

    [Fact]
    public async Task A_valid_image_in_an_unsupported_format_is_rejected()
    {
        using var image = new Image<SixLabors.ImageSharp.PixelFormats.Rgba32>(10, 10);
        using var gif = new MemoryStream();
        image.Save(gif, new SixLabors.ImageSharp.Formats.Gif.GifEncoder());
        gif.Position = 0;

        await Assert.ThrowsAsync<ValidationException>(() => _processor.ProcessAsync(gif));
    }

    [Fact]
    public async Task A_truncated_image_is_rejected_cleanly()
    {
        using var full = TestImages.Png(200, 200);
        var truncated = new MemoryStream(full.ToArray()[..40]);

        await Assert.ThrowsAsync<ValidationException>(() => _processor.ProcessAsync(truncated));
    }
}
