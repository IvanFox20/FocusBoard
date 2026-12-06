namespace FocusBoard.Server.Features.Tags.UpdateTag;

public record TagDto(
    int Id,
    string Name,
    string Color,
    bool IsGlobal,
    List<int> ProjectIds);