using FlipFlow.Application.Abstractions.Common;
using FlipFlow.Application.Abstractions.Items;
using FlipFlow.Application.Contracts.Items;
using FlipFlow.Domain.Entities;
using FlipFlow.Infrastructure.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace FlipFlow.Infrastructure.Services;

public sealed class ItemService(
    AppDbContext dbContext,
    IFileStorageService fileStorageService,
    IImageProcessor imageProcessor,
    ILogger<ItemService> logger) : IItemService
{
    public async Task<IReadOnlyList<ItemSummaryDto>> GetItemsAsync(CancellationToken cancellationToken = default)
    {
        var items = await dbContext.Items
            .AsNoTracking()
            .Include(x => x.Photos)
            .OrderByDescending(x => x.UpdatedAtUtc)
            .ToListAsync(cancellationToken);

        return items.Select(MapSummary).ToList();
    }

    public async Task<ItemDetailDto> GetItemAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);
        return MapDetail(item);
    }

    public async Task<ItemDetailDto> CreateItemAsync(SaveItemRequestDto request, CancellationToken cancellationToken = default)
    {
        var item = new Item();

        Apply(item, request);

        dbContext.Items.Add(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapDetail(item);
    }

    public async Task<ItemDetailDto> UpdateItemAsync(
        Guid itemId,
        SaveItemRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);

        Apply(item, request);

        await dbContext.SaveChangesAsync(cancellationToken);

        return MapDetail(item);
    }

    public async Task DeleteItemAsync(Guid itemId, CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);
        var photoPaths = item.Photos.SelectMany(PhotoFiles).ToList();

        dbContext.Items.Remove(item);
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var photoPath in photoPaths)
        {
            await TryDeleteAsync(photoPath, cancellationToken);
        }
    }

    public async Task<ItemPhotoDto> AddPhotoAsync(
        Guid itemId,
        Stream fileStream,
        string fileName,
        string contentType,
        CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);

        if (item.Photos.Count >= ItemPhotoUploadRules.MaxPhotosPerItem)
        {
            throw new ValidationException([
                new FluentValidation.Results.ValidationFailure("photos", $"You can upload up to {ItemPhotoUploadRules.MaxPhotosPerItem} photos per item.")
            ]);
        }

        // Validates by content, fixes orientation, strips metadata, and downsizes. The stored
        // bytes are always our own JPEG re-encode, never the uploaded file.
        var processed = await imageProcessor.ProcessAsync(fileStream, cancellationToken);

        StoredFileResult storedDisplay;
        StoredFileResult storedModel;
        using (var displayStream = new MemoryStream(processed.Display))
        {
            storedDisplay = await fileStorageService.SaveFileAsync(displayStream, "photo.jpg", "image/jpeg", cancellationToken);
        }

        try
        {
            using var modelStream = new MemoryStream(processed.ModelCopy);
            storedModel = await fileStorageService.SaveFileAsync(modelStream, "photo-model.jpg", "image/jpeg", cancellationToken);
        }
        catch
        {
            await TryDeleteAsync(storedDisplay.RelativePath, cancellationToken);
            throw;
        }

        var photo = new ItemPhoto
        {
            ItemId = item.Id,
            FileName = Path.GetFileName(fileName),
            StoredFileName = storedDisplay.StoredFileName,
            RelativePath = storedDisplay.RelativePath,
            ModelRelativePath = storedModel.RelativePath,
            ContentType = "image/jpeg",
            FileSizeBytes = storedDisplay.FileSizeBytes,
            Width = processed.Width,
            Height = processed.Height,
            SortOrder = item.Photos.Count == 0 ? 1 : item.Photos.Max(x => x.SortOrder) + 1,
            IsCover = item.Photos.Count == 0
        };

        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        // Ids are assigned client-side, so add via the DbSet to force an INSERT
        // (adding to the tracked item.Photos collection would be treated as an UPDATE).
        dbContext.ItemPhotos.Add(photo);

        await dbContext.SaveChangesAsync(cancellationToken);

        return MapPhoto(photo);
    }

    public async Task DeletePhotoAsync(Guid itemId, Guid photoId, CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);
        var photo = FindPhoto(item, photoId);
        var files = PhotoFiles(photo).ToList();

        dbContext.ItemPhotos.Remove(photo);
        item.Photos.Remove(photo);

        // Keep a cover: if the cover was removed, the first remaining photo takes over.
        if (photo.IsCover)
        {
            var next = item.Photos.OrderBy(x => x.SortOrder).FirstOrDefault();
            if (next is not null)
            {
                next.IsCover = true;
            }
        }

        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        foreach (var file in files)
        {
            await TryDeleteAsync(file, cancellationToken);
        }
    }

    public async Task<ItemDetailDto> SetCoverPhotoAsync(Guid itemId, Guid photoId, CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);
        var cover = FindPhoto(item, photoId);

        foreach (var photo in item.Photos)
        {
            photo.IsCover = photo.Id == cover.Id;
        }

        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapDetail(item);
    }

    public async Task<ItemDetailDto> ReorderPhotosAsync(Guid itemId, IReadOnlyList<Guid> photoIds, CancellationToken cancellationToken = default)
    {
        var item = await GetItemEntityAsync(itemId, cancellationToken);

        var existing = item.Photos.Select(x => x.Id).ToHashSet();
        if (photoIds.Count != existing.Count || !existing.SetEquals(photoIds))
        {
            throw new ValidationException([
                new FluentValidation.Results.ValidationFailure("photoIds", "The order must list every photo on the item exactly once.")
            ]);
        }

        for (var index = 0; index < photoIds.Count; index++)
        {
            item.Photos.First(x => x.Id == photoIds[index]).SortOrder = index + 1;
        }

        item.UpdatedAtUtc = DateTimeOffset.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return MapDetail(item);
    }

    private static ItemPhoto FindPhoto(Item item, Guid photoId) =>
        item.Photos.FirstOrDefault(x => x.Id == photoId)
        ?? throw new KeyNotFoundException($"Photo '{photoId}' was not found on this item.");

    private static IEnumerable<string> PhotoFiles(ItemPhoto photo)
    {
        yield return photo.RelativePath;
        if (!string.IsNullOrEmpty(photo.ModelRelativePath))
        {
            yield return photo.ModelRelativePath;
        }
    }

    private async Task TryDeleteAsync(string relativePath, CancellationToken cancellationToken)
    {
        try
        {
            await fileStorageService.DeleteFileAsync(relativePath, cancellationToken);
        }
        catch (Exception exception)
        {
            logger.LogWarning(exception, "Unable to delete stored file {Path}", relativePath);
        }
    }

    private async Task<Item> GetItemEntityAsync(Guid itemId, CancellationToken cancellationToken)
    {
        var item = await dbContext.Items
            .Include(x => x.Photos)
            .FirstOrDefaultAsync(x => x.Id == itemId, cancellationToken);

        return item ?? throw new KeyNotFoundException("The requested item could not be found.");
    }

    private static void Apply(Item item, SaveItemRequestDto request)
    {
        item.Title = request.Title.Trim();
        item.Brand = (request.Brand ?? string.Empty).Trim();
        item.Model = (request.Model ?? string.Empty).Trim();
        item.Category = (request.Category ?? string.Empty).Trim();
        item.Condition = request.Condition;
        item.Description = (request.Description ?? string.Empty).Trim();
        item.AskingPrice = decimal.Round(request.AskingPrice, 2, MidpointRounding.AwayFromZero);
        item.Status = request.Status;
    }

    private static ItemSummaryDto MapSummary(Item item)
    {
        var orderedPhotos = OrderPhotos(item.Photos);
        var primaryPhoto = orderedPhotos.FirstOrDefault(x => x.IsCover) ?? orderedPhotos.FirstOrDefault();

        return new ItemSummaryDto
        {
            Id = item.Id,
            Title = item.Title,
            Brand = item.Brand,
            Model = item.Model,
            Category = item.Category,
            Condition = item.Condition,
            AskingPrice = item.AskingPrice,
            Status = item.Status,
            PhotoCount = orderedPhotos.Count,
            PrimaryPhotoRelativePath = primaryPhoto?.RelativePath,
            UpdatedAtUtc = item.UpdatedAtUtc
        };
    }

    private static ItemDetailDto MapDetail(Item item)
    {
        return new ItemDetailDto
        {
            Id = item.Id,
            Title = item.Title,
            Brand = item.Brand,
            Model = item.Model,
            Category = item.Category,
            Condition = item.Condition,
            Description = item.Description,
            ConditionNotes = item.ConditionNotes,
            PurchaseCost = item.PurchaseCost,
            AiEstimateLow = item.AiEstimateLow,
            AiEstimateHigh = item.AiEstimateHigh,
            AskingPrice = item.AskingPrice,
            Status = item.Status,
            CreatedAtUtc = item.CreatedAtUtc,
            UpdatedAtUtc = item.UpdatedAtUtc,
            Photos = OrderPhotos(item.Photos).Select(MapPhoto).ToList()
        };
    }

    private static ItemPhotoDto MapPhoto(ItemPhoto photo)
    {
        return new ItemPhotoDto
        {
            Id = photo.Id,
            FileName = photo.FileName,
            ContentType = photo.ContentType,
            FileSizeBytes = photo.FileSizeBytes,
            SortOrder = photo.SortOrder,
            IsCover = photo.IsCover,
            Width = photo.Width,
            Height = photo.Height,
            RelativePath = photo.RelativePath,
            CreatedAtUtc = photo.CreatedAtUtc
        };
    }

    private static List<ItemPhoto> OrderPhotos(IEnumerable<ItemPhoto> photos)
    {
        return photos
            .OrderByDescending(x => x.IsCover)
            .ThenBy(x => x.SortOrder)
            .ThenBy(x => x.CreatedAtUtc)
            .ToList();
    }
}
