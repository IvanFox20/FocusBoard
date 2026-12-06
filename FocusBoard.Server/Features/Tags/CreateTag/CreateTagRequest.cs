namespace FocusBoard.Server.Features.Tags.CreateTag;

public record CreateTagRequest(
    string Name,
    string Color,
    bool IsGlobal,
    List<int> ProjectIds);