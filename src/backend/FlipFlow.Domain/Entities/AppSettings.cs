using FlipFlow.Domain.Enums;

namespace FlipFlow.Domain.Entities;

public sealed class AppSettings
{
    public const int SingletonId = 1;

    public int Id { get; init; } = SingletonId;
    public string? LmStudioBaseUrl { get; set; }
    public string? LmStudioModel { get; set; }
    public int? LmStudioTimeoutSeconds { get; set; }
    public int? LmStudioMaxImages { get; set; }
    public string? DefaultPickupNote { get; set; }
    public string? Currency { get; set; }
    public string? Locale { get; set; }
    public PhotoRetentionMode? PhotoRetentionMode { get; set; }
    public int? PhotoRetentionDays { get; set; }
}
