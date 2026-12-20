namespace FlipFlow.Application.Contracts.Items;

public sealed class ReorderPhotosRequestDto
{
    public List<Guid> PhotoIds { get; set; } = [];
}
