using FlipFlow.Application.Contracts.Settings;

namespace FlipFlow.Application.Abstractions.Settings;

public interface ISettingsService
{
    Task<AppSettingsDto> GetAsync(CancellationToken cancellationToken = default);
    Task<AppSettingsDto> UpdateAsync(AppSettingsDto settings, CancellationToken cancellationToken = default);
}
