using System.Text.Json.Serialization;
using FlipFlow.Domain.Enums;

namespace FlipFlow.Application.Contracts.Settings;

public sealed record AppSettingsDto
{
    public const string SectionName = "AppSettings";

    [JsonRequired]
    public string LmStudioBaseUrl { get; init; } = string.Empty;

    [JsonRequired]
    public string LmStudioModel { get; init; } = string.Empty;

    [JsonRequired]
    public int LmStudioTimeoutSeconds { get; init; } = 120;

    [JsonRequired]
    public int LmStudioMaxImages { get; init; } = 4;

    [JsonRequired]
    public string DefaultPickupNote { get; init; } = string.Empty;

    [JsonRequired]
    public string Currency { get; init; } = "USD";

    [JsonRequired]
    public string Locale { get; init; } = "en-US";

    [JsonRequired]
    public PhotoRetentionMode PhotoRetentionMode { get; init; } = PhotoRetentionMode.Keep;

    [JsonRequired]
    public int PhotoRetentionDays { get; init; } = 90;
}
