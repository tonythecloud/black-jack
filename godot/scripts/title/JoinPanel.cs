using System;
using System.Threading;
using Godot;

namespace BlackjackGodot;

/// <summary>Join form: name and room code, then connects.</summary>
public partial class JoinPanel : OverlayPanel
{
    /// <summary>Fired when connected. GameSession is already filled in.</summary>
    public event Action? Succeeded;

    private LineEdit _nameInput = null!;
    private LineEdit _roomCodeInput = null!;
    private Button _joinButton = null!;
    private Label _statusLabel = null!;

    private CancellationTokenSource? _connecting;

    public override void _Ready()
    {
        base._Ready();
        _nameInput = GetNode<LineEdit>("%JoinNameInput");
        _roomCodeInput = GetNode<LineEdit>("%RoomCodeInput");
        _joinButton = GetNode<Button>("%ConnectButton");
        _statusLabel = GetNode<Label>("%JoinStatusLabel");

        _joinButton.Pressed += OnJoinPressed;
        _roomCodeInput.TextSubmitted += _ => OnJoinPressed();
    }

    public override void Open()
    {
        if (_nameInput.Text == "") _nameInput.Text = UserSettings.PlayerName;
        if (_roomCodeInput.Text == "") _roomCodeInput.Text = UserSettings.LastRoomCode;
        _statusLabel.Text = "";
        SetBusy(false);
        base.Open();
    }

    private async void OnJoinPressed()
    {
        if (_connecting is not null) return;

        string name = _nameInput.Text.Trim();
        string code = _roomCodeInput.Text.Trim();
        if (name == "")
        {
            ShowError("Enter your name first.");
            _nameInput.GrabFocus();
            return;
        }
        if (!RoomCode.TryParse(code, out _, out _))
        {
            ShowError("Invalid room code. Use the host's IP, e.g. 192.168.1.20");
            _roomCodeInput.GrabFocus();
            return;
        }

        _connecting = new CancellationTokenSource();
        SetBusy(true);
        _statusLabel.Modulate = Colors.White;
        _statusLabel.Text = $"Connecting to {code}…";

        try
        {
            SessionResult result = await GameSession.Instance.Service.JoinAsync(new JoinOptions(name, code), _connecting.Token);
            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            UserSettings.PlayerName = name;
            UserSettings.LastRoomCode = code;
            UserSettings.Save();

            GameSession session = GameSession.Instance;
            session.Role = SessionRole.Client;
            session.PlayerName = name;
            session.RoomCode = result.RoomCode;
            Succeeded?.Invoke();
        }
        catch (OperationCanceledException)
        {
            _statusLabel.Text = "Cancelled.";
        }
        finally
        {
            _connecting?.Dispose();
            _connecting = null;
            SetBusy(false);
        }
    }

    protected override void OnBackRequested()
    {
        if (_connecting is not null) _connecting.Cancel();
        else Close();
    }

    private void SetBusy(bool busy)
    {
        _joinButton.Disabled = busy;
        _nameInput.Editable = !busy;
        _roomCodeInput.Editable = !busy;
        if (CloseButton is not null) CloseButton.Text = busy ? "Cancel" : "Back";
    }

    private void ShowError(string message)
    {
        _statusLabel.Modulate = new Color(1f, 0.45f, 0.45f);
        _statusLabel.Text = message;
    }
}
