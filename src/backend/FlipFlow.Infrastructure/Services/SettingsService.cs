using System.Globalization;
using FlipFlow.Application.Abstractions.Settings;
using FlipFlow.Application.Contracts.Settings;
using FlipFlow.Domain.Entities;
using FlipFlow.Infrastructure.Data;
using FluentValidation;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace FlipFlow.Infrastructure.Services;

public sealed class SettingsService(
    AppDbContext dbContext,
    IOptions<AppSettingsDto> defaults,
    IValidator<AppSettingsDto> validator) : ISettingsService
{
    public async Task<AppSettingsDto> GetAsync(CancellationToken cancellationToken = default)
    {
        var saved = await dbContext.AppSettings.AsNoTracking().SingleAsync(cancellationToken);
        var configured = defaults.Value;

        return new AppSettingsDto
        {
            LmStudioBaseUrl = saved.LmStudioBaseUrl ?? configured.LmStudioBaseUrl,
            LmStudioModel = saved.LmStudioModel ?? configured.LmStudioModel,
            LmStudioTimeoutSeconds = saved.LmStudioTimeoutSeconds ?? configured.LmStudioTimeoutSeconds,
            LmStudioMaxImages = saved.LmStudioMaxImages ?? configured.LmStudioMaxImages,
            DefaultPickupNote = saved.DefaultPickupNote ?? configured.DefaultPickupNote,
            Currency = saved.Currency ?? configured.Currency,
            Locale = saved.Locale ?? configured.Locale,
            PhotoRetentionMode = saved.PhotoRetentionMode ?? configured.PhotoRetentionMode,
            PhotoRetentionDays = saved.PhotoRetentionDays ?? configured.PhotoRetentionDays
        };
    }

    public async Task<AppSettingsDto> UpdateAsync(AppSettingsDto settings, CancellationToken cancellationToken = default)
    {
        await validator.ValidateAndThrowAsync(settings, cancellationToken);

        var saved = settings with
        {
            LmStudioBaseUrl = settings.LmStudioBaseUrl.Trim().TrimEnd('/'),
            LmStudioModel = settings.LmStudioModel.Trim(),
            DefaultPickupNote = settings.DefaultPickupNote.Trim(),
            Currency = settings.Currency.ToUpperInvariant(),
            Locale = CultureInfo.GetCultureInfo(settings.Locale.Trim()).Name
        };

        var rowsUpdated = await dbContext.AppSettings.Where(x => x.Id == AppSettings.SingletonId)
            .ExecuteUpdateAsync(update => update
                .SetProperty(x => x.LmStudioBaseUrl, saved.LmStudioBaseUrl)
                .SetProperty(x => x.LmStudioModel, saved.LmStudioModel)
                .SetProperty(x => x.LmStudioTimeoutSeconds, saved.LmStudioTimeoutSeconds)
                .SetProperty(x => x.LmStudioMaxImages, saved.LmStudioMaxImages)
                .SetProperty(x => x.DefaultPickupNote, saved.DefaultPickupNote)
                .SetProperty(x => x.Currency, saved.Currency)
                .SetProperty(x => x.Locale, saved.Locale)
                .SetProperty(x => x.PhotoRetentionMode, saved.PhotoRetentionMode)
                .SetProperty(x => x.PhotoRetentionDays, saved.PhotoRetentionDays), cancellationToken);

        if (rowsUpdated == 0)
        {
            throw new InvalidOperationException("The app settings row is missing.");
        }

        return saved;
    }
}
