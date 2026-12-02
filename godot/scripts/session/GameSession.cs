using Godot;

namespace BlackjackGodot;

/// <summary>
/// Autoload (always loaded, survives scene changes). Holds who this player is, which room
/// they are in, their assigned seat index, and the active TCP network service.
/// </summary>
public partial class GameSession : Node
{
    public const int DefaultPort = 5000;

    public static GameSession Instance { get; private set; } = null!;

    /// <summary>Real TCP socket implementation. Swap back to FakeSessionService only for UI tests.</summary>
    public ISessionService Service { get; set; } = new TcpSessionService();

    public TcpSessionService? Network => Service as TcpSessionService;

    public SessionRole Role { get; set; } = SessionRole.None;
    public string PlayerName { get; set; } = "";
    public string RoomCode { get; set; } = "";
    public int AssignedSeatIndex { get; set; } = -1;
    public HostOptions? RoomOptions { get; set; }

    public bool IsMultiplayer => Role != SessionRole.None;

    public override void _EnterTree()
    {
        Instance = this;
        UserSettings.Load();
        UserSettings.Apply();
    }

    public override void _ExitTree()
    {
        Network?.Disconnect();
    }

    public void Leave()
    {
        Network?.Disconnect();
        Role = SessionRole.None;
        RoomCode = "";
        AssignedSeatIndex = -1;
        RoomOptions = null;
    }
}
