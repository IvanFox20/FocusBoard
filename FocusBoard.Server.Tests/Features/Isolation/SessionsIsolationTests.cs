using FocusBoard.Server.Domain;
using FocusBoard.Server.Features.Sessions.CompleteSession;
using FocusBoard.Server.Features.Sessions.GetActiveSession;
using FocusBoard.Server.Features.Sessions.StartSession;
using FocusBoard.Server.Tests.Infrastructure;

namespace FocusBoard.Server.Tests.Features.Isolation;

public class SessionsIsolationTests : IDisposable
{
    private readonly TestDatabase _testDb;
    private readonly HybridCacheSpy _cache;
    private readonly StartSessionHandler _start;
    private readonly CompleteSessionHandler _complete;
    private readonly GetActiveSessionHandler _getActive;
    private readonly int _aliceId;
    private readonly int _bobId;

    public SessionsIsolationTests()
    {
        _testDb = new TestDatabase();
        _cache = new HybridCacheSpy();

        _start = new StartSessionHandler(_testDb.Db, _cache);
        _complete = new CompleteSessionHandler(_testDb.Db, _cache);
        _getActive = new GetActiveSessionHandler(_testDb.Db, _cache);

        _aliceId = _testDb.CreateUserAsync("alice@test.com").GetAwaiter().GetResult();
        _bobId = _testDb.CreateUserAsync("bob@test.com").GetAwaiter().GetResult();
    }

    public void Dispose() => _testDb.Dispose();

    [Fact]
    public async Task GetActive_returns_null_for_other_users_session()
    {
        await _start.Handle(_aliceId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        var bobActive = await _getActive.Handle(_bobId, CancellationToken.None);

        Assert.Null(bobActive);

        // А у Алисы — есть
        var aliceActive = await _getActive.Handle(_aliceId, CancellationToken.None);
        Assert.NotNull(aliceActive);
    }

    [Fact]
    public async Task Complete_returns_null_for_other_users_session()
    {
        var aliceSession = await _start.Handle(_aliceId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        var result = await _complete.Handle(_bobId, aliceSession!.Id, CancellationToken.None);

        Assert.Null(result);
    }

    [Fact]
    public async Task Start_creates_session_with_current_user_id()
    {
        var session = await _start.Handle(_aliceId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        Assert.NotNull(session);

        var dbSession = await _testDb.Db.PomodoroSessions.FindAsync(session.Id);
        Assert.Equal(_aliceId, dbSession!.UserId);
    }

    [Fact]
    public async Task Two_users_can_have_active_sessions_simultaneously()
    {
        await _start.Handle(_aliceId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);
        await _start.Handle(_bobId,
            new StartSessionRequest(null, SessionMode.Focus), CancellationToken.None);

        var aliceActive = await _getActive.Handle(_aliceId, CancellationToken.None);
        var bobActive = await _getActive.Handle(_bobId, CancellationToken.None);

        Assert.NotNull(aliceActive);
        Assert.NotNull(bobActive);
        Assert.NotEqual(aliceActive!.Id, bobActive!.Id);
    }
}