namespace FocusBoard.Server.Features.Tags.GetTags;

public record TagDto(
    int Id,
    string Name,
    string Color,
    bool IsGlobal,
    List<int> ProjectIds);