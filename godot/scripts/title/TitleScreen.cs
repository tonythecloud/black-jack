using Godot;

namespace BlackjackGodot;

/// <summary>
/// Main menu. Opens the Host / Join / Settings / How to Play panels on top of itself
/// (so nothing typed is lost) and goes to the lobby after a successful host or join.
/// </summary>
public partial class TitleScreen : Control
{
    private const string LobbyScenePath = "res://scenes/Lobby.tscn";
    private const string MainTableScenePath = "res://scenes/MainTable.tscn";

    private Control _mainMenu = null!;
    private Button _playLocalButton = null!;
    private Button _hostButton = null!;
    private Button _joinButton = null!;
    private Button _settingsButton = null!;
    private Button _howToPlayButton = null!;
    private Button _quitButton = null!;

    private HostPanel _hostPanel = null!;
    private JoinPanel _joinPanel = null!;
    private OverlayPanel _settingsPanel = null!;
    private OverlayPanel _howToPlayPanel = null!;

    private Button? _lastOpener;

    public override void _Ready()
    {
        _mainMenu = GetNode<Control>("%MainMenu");
        _playLocalButton = GetNode<Button>("%PlayLocalButton");
        _hostButton = GetNode<Button>("%HostButton");
        _joinButton = GetNode<Button>("%JoinButton");
        _settingsButton = GetNode<Button>("%SettingsButton");
        _howToPlayButton = GetNode<Button>("%HowToPlayButton");
        _quitButton = GetNode<Button>("%QuitButton");

        _hostPanel = GetNode<HostPanel>("%HostPanel");
        _joinPanel = GetNode<JoinPanel>("%JoinPanel");
        _settingsPanel = GetNode<OverlayPanel>("%SettingsPanel");
        _howToPlayPanel = GetNode<OverlayPanel>("%HowToPlayPanel");

        _playLocalButton.Pressed += GoToMainTable;
        _hostButton.Pressed += () => OpenPanel(_hostPanel, _hostButton);
        _joinButton.Pressed += () => OpenPanel(_joinPanel, _joinButton);
        _settingsButton.Pressed += () => OpenPanel(_settingsPanel, _settingsButton);
        _howToPlayButton.Pressed += () => OpenPanel(_howToPlayPanel, _howToPlayButton);
        _quitButton.Pressed += () => GetTree().Quit();

        // "Quit (where supported)": a browser or phone build can't close itself.
        _quitButton.Visible = !OS.HasFeature("web") && !OS.HasFeature("mobile");

        foreach (OverlayPanel panel in new[] { _hostPanel, _joinPanel, _settingsPanel, _howToPlayPanel })
            panel.Closed += OnPanelClosed;

        _hostPanel.Succeeded += GoToLobby;
        _joinPanel.Succeeded += GoToLobby;

        GameSession.Instance.Leave();   // coming back from the lobby resets the session
        _playLocalButton.GrabFocus();
    }

    private void OpenPanel(OverlayPanel panel, Button opener)
    {
        _lastOpener = opener;
        _mainMenu.Visible = false;
        panel.Open();
    }

    private void OnPanelClosed()
    {
        _mainMenu.Visible = true;
        (_lastOpener ?? _hostButton).GrabFocus();   // keyboard/controller focus returns where it was
    }

    private void GoToLobby()
    {
        GetTree().ChangeSceneToFile(LobbyScenePath);
    }

    private void GoToMainTable()
    {
        Error error = GetTree().ChangeSceneToFile(MainTableScenePath);
        if (error != Error.Ok)
        {
            GD.PushError($"Could not open the local blackjack table: {error}");
        }
    }
}
