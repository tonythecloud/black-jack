using System.Threading;
using System.Threading.Tasks;

namespace BlackjackGodot;

/// <summary>
/// Pretend network layer so the title screen can be built and tested before the real one exists.
/// Special room codes trigger each error screen:
///   10.0.0.98 -> connection failed,  10.0.0.99 -> room full,  anything badly formatted -> invalid code.
/// </summary>
public sealed class FakeSessionService : ISessionService
{
    public async Task<SessionResult> HostAsync(HostOptions options, CancellationToken cancel)
    {
        await Task.Delay(800, cancel);
        return SessionResult.Ok($"{RoomCode.LanAddress()}:{GameSession.DefaultPort}");
    }

    public async Task<SessionResult> JoinAsync(JoinOptions options, CancellationToken cancel)
    {
        if (!RoomCode.TryParse(options.RoomCode, out string host, out _))
            return SessionResult.Fail(SessionError.InvalidCode, "Invalid room code. Use the host's IP, e.g. 192.168.1.20");

        await Task.Delay(1500, cancel);   // pretend the network is slow

        return host switch
        {
            "10.0.0.98" => SessionResult.Fail(SessionError.ConnectionFailed, "Couldn't connect. Is the host's game open and on the same network?"),
            "10.0.0.99" => SessionResult.Fail(SessionError.RoomFull, "The room is full."),
            _ => SessionResult.Ok(options.RoomCode.Trim()),
        };
    }
}
