using Godot;

namespace BlackjackGodot;

/// <summary>
/// Placeholder lobby so Host/Join have somewhere to go. Shows the room code to share.
/// The multiplayer code will fill in the player list and the Start button.
/// </summary>
public partial class Lobby : Control
{
    private const string TitleScenePath = "res://scenes/title/TitleScreen.tscn";

    public override void _Ready()
    {
        GameSession session = GameSession.Instance;

        GetNode<Label>("%RoomCodeLabel").Text = $"Room code: {session.RoomCode}";
        GetNode<Label>("%RoleLabel").Text = session.Role == SessionRole.Host
            ? $"{session.PlayerName}, you're the host. Share the room code with your friends."
            : $"{session.PlayerName}, you're connected. Waiting for the host…";

        Button leave = GetNode<Button>("%LeaveButton");
        leave.Pressed += () => GetTree().ChangeSceneToFile(TitleScenePath);
        leave.GrabFocus();
    }
}
