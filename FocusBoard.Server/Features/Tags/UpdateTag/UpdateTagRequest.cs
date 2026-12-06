namespace FocusBoard.Server.Features.Tags.UpdateTag;

public record UpdateTagRequest(
    string Name,
    string Color,
    bool IsGlobal,
    List<int> ProjectIds);