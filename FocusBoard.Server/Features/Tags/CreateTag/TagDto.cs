namespace FocusBoard.Server.Features.Tags.CreateTag;

public record TagDto(
    int Id,
    string Name,
    string Color,
    bool IsGlobal,
    List<int> ProjectIds);