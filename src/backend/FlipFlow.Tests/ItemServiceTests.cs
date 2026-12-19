using FlipFlow.Application.Abstractions.Common;
using FlipFlow.Application.Contracts.Items;
using FlipFlow.Domain.Entities;
using FlipFlow.Domain.Enums;
using FlipFlow.Infrastructure.Files;
using FlipFlow.Infrastructure.Services;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;

namespace FlipFlow.Tests;

public sealed class ItemServiceTests : IClassFixture<SqliteDbFixture>
{
    private readonly SqliteDbFixture _db;

    public ItemServiceTests(SqliteDbFixture db) => _db = db;

    private ItemService CreateService() =>
        new(_db.CreateContext(), new NoopFileStorage(), new ImageSharpImageProcessor(), NullLogger<ItemService>.Instance);

    private static SaveItemRequestDto Request(string title, decimal price = 25.5m) => new()
    {
        Title = title,
        Brand = "IKEA",
        Model = "X1",
        Category = "Home",
        Condition = ItemCondition.Good,
        Description = "  a lamp  ",
        AskingPrice = price,
        Status = ItemStatus.Draft
    };

    [Fact]
    public async Task Create_then_read_round_trips_the_item()
    {
        var created = await CreateService().CreateItemAsync(Request("Round trip lamp"));

        var read = await CreateService().GetItemAsync(created.Id);

        Assert.Equal("Round trip lamp", read.Title);
        Assert.Equal("a lamp", read.Description);
        Assert.Equal(25.5m, read.AskingPrice);
        Assert.Equal(ItemStatus.Draft, read.Status);
        Assert.Empty(read.Photos);
    }

    [Theory]
    [InlineData(0.01)]
    [InlineData(19.99)]
    [InlineData(1234567.89)]
    public async Task Money_survives_storage_exactly(double price)
    {
        var amount = (decimal)price;
        var created = await CreateService().CreateItemAsync(Request($"Price {amount}", amount));

        var read = await CreateService().GetItemAsync(created.Id);

        Assert.Equal(amount, read.AskingPrice);
    }

    [Fact]
    public async Task List_orders_by_most_recently_updated_first()
    {
        var older = await CreateService().CreateItemAsync(Request("Older item"));
        await Task.Delay(20);
        var newer = await CreateService().CreateItemAsync(Request("Newer item"));
        await Task.Delay(20);
        await CreateService().UpdateItemAsync(older.Id, Request("Older item, edited"));

        var items = await CreateService().GetItemsAsync();
        var ids = items.Select(x => x.Id).ToList();

        Assert.True(ids.IndexOf(older.Id) < ids.IndexOf(newer.Id));
    }

    private async Task<ItemPhotoDto> AddPhoto(Guid itemId)
    {
        using var stream = TestImages.Png();
        return await CreateService().AddPhotoAsync(itemId, stream, "a.png", "image/png");
    }

    [Fact]
    public async Task Adding_a_photo_inserts_a_row_and_marks_the_first_as_cover()
    {
        var created = await CreateService().CreateItemAsync(Request("Photo item"));

        var first = await AddPhoto(created.Id);
        var second = await AddPhoto(created.Id);

        Assert.True(first.IsCover);
        Assert.False(second.IsCover);
        Assert.Equal((40, 30), (first.Width, first.Height));
        var stored = await _db.CreateContext().ItemPhotos.SingleAsync(x => x.Id == first.Id);
        Assert.NotEqual(stored.RelativePath, stored.ModelRelativePath);
        Assert.Equal(2, await _db.CreateContext().ItemPhotos.CountAsync(x => x.ItemId == created.Id));
    }

    [Fact]
    public async Task Uploading_a_fake_image_stores_nothing()
    {
        var created = await CreateService().CreateItemAsync(Request("Fake photo"));
        using var fake = new MemoryStream([1, 2, 3]);

        await Assert.ThrowsAsync<FluentValidation.ValidationException>(
            () => CreateService().AddPhotoAsync(created.Id, fake, "a.jpg", "image/jpeg"));

        Assert.False(await _db.CreateContext().ItemPhotos.AnyAsync(x => x.ItemId == created.Id));
    }

    [Fact]
    public async Task Setting_a_cover_moves_the_flag_and_lists_it_first()
    {
        var created = await CreateService().CreateItemAsync(Request("Cover item"));
        await AddPhoto(created.Id);
        var second = await AddPhoto(created.Id);

        var detail = await CreateService().SetCoverPhotoAsync(created.Id, second.Id);

        Assert.Equal(second.Id, detail.Photos[0].Id);
        Assert.Single(detail.Photos, x => x.IsCover);
    }

    [Fact]
    public async Task Reordering_persists_the_new_order_and_rejects_incomplete_lists()
    {
        var created = await CreateService().CreateItemAsync(Request("Order item"));
        var a = await AddPhoto(created.Id);
        var b = await AddPhoto(created.Id);
        var c = await AddPhoto(created.Id);

        await CreateService().ReorderPhotosAsync(created.Id, [c.Id, a.Id, b.Id]);

        var detail = await CreateService().GetItemAsync(created.Id);
        // a stays first because it is the cover; the rest follow the saved order.
        Assert.Equal([a.Id, c.Id, b.Id], detail.Photos.Select(x => x.Id));
        await Assert.ThrowsAsync<FluentValidation.ValidationException>(
            () => CreateService().ReorderPhotosAsync(created.Id, [a.Id, b.Id]));
    }

    [Fact]
    public async Task Deleting_the_cover_promotes_the_next_photo()
    {
        var created = await CreateService().CreateItemAsync(Request("Delete cover"));
        var first = await AddPhoto(created.Id);
        var second = await AddPhoto(created.Id);

        await CreateService().DeletePhotoAsync(created.Id, first.Id);

        var detail = await CreateService().GetItemAsync(created.Id);
        var remaining = Assert.Single(detail.Photos);
        Assert.Equal(second.Id, remaining.Id);
        Assert.True(remaining.IsCover);
    }

    [Fact]
    public async Task Deleting_an_unknown_photo_throws_not_found()
    {
        var created = await CreateService().CreateItemAsync(Request("No photo"));

        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().DeletePhotoAsync(created.Id, Guid.NewGuid()));
    }

    [Fact]
    public async Task Deleting_an_item_removes_its_photos()
    {
        var created = await CreateService().CreateItemAsync(Request("Delete me"));
        await AddPhoto(created.Id);

        await CreateService().DeleteItemAsync(created.Id);

        Assert.False(await _db.CreateContext().Items.AnyAsync(x => x.Id == created.Id));
        Assert.False(await _db.CreateContext().ItemPhotos.AnyAsync(x => x.ItemId == created.Id));
    }

    [Fact]
    public void A_title_alone_is_a_valid_draft_but_a_blank_title_is_not()
    {
        var validator = new FlipFlow.Application.Validators.Items.SaveItemRequestDtoValidator();

        Assert.True(validator.Validate(new SaveItemRequestDto { Title = "Quick draft" }).IsValid);
        Assert.False(validator.Validate(new SaveItemRequestDto { Title = "  " }).IsValid);
    }

    [Fact]
    public async Task Reading_a_missing_item_throws_not_found()
    {
        await Assert.ThrowsAsync<KeyNotFoundException>(() => CreateService().GetItemAsync(Guid.NewGuid()));
    }

    private sealed class NoopFileStorage : IFileStorageService
    {
        public Task<StoredFileResult> SaveFileAsync(Stream fileStream, string originalFileName, string contentType, CancellationToken cancellationToken = default)
        {
            var stored = $"{Guid.NewGuid():N}.png";
            return Task.FromResult(new StoredFileResult(originalFileName, stored, $"/storage/uploads/{stored}", contentType, fileStream.Length));
        }

        public Task DeleteFileAsync(string relativePath, CancellationToken cancellationToken = default) => Task.CompletedTask;
    }
}
