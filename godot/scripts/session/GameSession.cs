using Godot;

namespace BlackjackGodot;

/// <summary>
/// Autoload (always loaded, survives scene changes). Holds who this player is and which room
/// they are in, and which network implementation the game uses.
/// </summary>
public partial class GameSession : Node
{
    public const int DefaultPort = 5000;

    public static GameSession Instance { get; private set; } = null!;

    /// <summary>Swap this for the real TCP implementation when it is ready. Nothing else changes.</summary>
    public ISessionService Service { get; set; } = new FakeSessionService();

    public SessionRole Role { get; set; } = SessionRole.None;
    public string PlayerName { get; set; } = "";
    public string RoomCode { get; set; } = "";
    public HostOptions? RoomOptions { get; set; }

    public override void _EnterTree()
    {
        Instance = this;
        UserSettings.Load();
        UserSettings.Apply();
    }

    public void Leave()
    {
        Role = SessionRole.None;
        RoomCode = "";
        RoomOptions = null;
    }
}
