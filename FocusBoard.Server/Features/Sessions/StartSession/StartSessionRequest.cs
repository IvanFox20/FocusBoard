using FocusBoard.Server.Domain;

namespace FocusBoard.Server.Features.Sessions.StartSession;

public record StartSessionRequest(int? TaskItemId, SessionMode Mode);