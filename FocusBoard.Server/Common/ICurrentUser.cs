namespace FocusBoard.Server.Common;

public interface ICurrentUser
{
    int UserId { get; }
    bool IsAuthenticated { get; }
}