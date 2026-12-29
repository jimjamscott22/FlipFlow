namespace FlipFlow.Application.Contracts.Content;

public class DraftContent
{
    public const int MaxDescriptionLength = 4000;
    public const int MaxConditionNotesLength = 4000;

    public string Title { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string Brand { get; set; } = string.Empty;
    public string Model { get; set; } = string.Empty;
    public string Category { get; set; } = string.Empty;
    public string ConditionNotes { get; set; } = string.Empty;
    public string[] MissingInfo { get; set; } = [];
}
