using System.Threading;
using System.Threading.Tasks;

namespace BlackjackGodot;

/// <summary>
/// Everything the title screen needs from networking. The UI only calls these two methods,
/// so the TCP code can change without touching any screen.
/// Until the real implementation exists, FakeSessionService stands in for it.
/// </summary>
public interface ISessionService
{
    /// <summary>Opens a room on this computer. On success, RoomCode is what other players type.</summary>
    Task<SessionResult> HostAsync(HostOptions options, CancellationToken cancel);

    /// <summary>Connects to a room. Throws OperationCanceledException if cancelled.</summary>
    Task<SessionResult> JoinAsync(JoinOptions options, CancellationToken cancel);
}
