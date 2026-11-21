using System;
using System.Threading;
using Godot;

namespace BlackjackGodot;

/// <summary>Host form: name, player limit and table rules, then creates the room.</summary>
public partial class HostPanel : OverlayPanel
{
    /// <summary>Fired when the room was created. GameSession is already filled in.</summary>
    public event Action? Succeeded;

    private LineEdit _nameInput = null!;
    private SpinBox _maxPlayersInput = null!;
    private SpinBox _minBetInput = null!;
    private SpinBox _startingChipsInput = null!;
    private Button _createButton = null!;
    private Label _statusLabel = null!;

    private CancellationTokenSource? _connecting;

    public override void _Ready()
    {
        base._Ready();
        _nameInput = GetNode<LineEdit>("%HostNameInput");
        _maxPlayersInput = GetNode<SpinBox>("%MaxPlayersInput");
        _minBetInput = GetNode<SpinBox>("%MinBetInput");
        _startingChipsInput = GetNode<SpinBox>("%StartingChipsInput");
        _createButton = GetNode<Button>("%CreateButton");
        _statusLabel = GetNode<Label>("%HostStatusLabel");

        _createButton.Pressed += OnCreatePressed;
        _nameInput.TextSubmitted += _ => OnCreatePressed();
    }

    public override void Open()
    {
        if (_nameInput.Text == "") _nameInput.Text = UserSettings.PlayerName;
        _statusLabel.Text = "";
        SetBusy(false);
        base.Open();
    }

    private async void OnCreatePressed()
    {
        if (_connecting is not null) return;   // already working: ignore double clicks

        string name = _nameInput.Text.Trim();
        if (name == "")
        {
            ShowError("Enter your name first.");
            _nameInput.GrabFocus();
            return;
        }

        var options = new HostOptions(name, (int)_maxPlayersInput.Value, (int)_minBetInput.Value, (int)_startingChipsInput.Value);

        _connecting = new CancellationTokenSource();
        SetBusy(true);
        _statusLabel.Modulate = Colors.White;
        _statusLabel.Text = "Creating room…";

        try
        {
            SessionResult result = await GameSession.Instance.Service.HostAsync(options, _connecting.Token);
            if (!result.Success)
            {
                ShowError(result.Message);
                return;
            }

            UserSettings.PlayerName = name;
            UserSettings.Save();

            GameSession session = GameSession.Instance;
            session.Role = SessionRole.Host;
            session.PlayerName = name;
            session.RoomCode = result.RoomCode;
            session.RoomOptions = options;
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
        if (_connecting is not null) _connecting.Cancel();   // first press cancels the request
        else Close();                                         // second press leaves the panel
    }

    private void SetBusy(bool busy)
    {
        _createButton.Disabled = busy;
        _nameInput.Editable = !busy;
        _maxPlayersInput.Editable = !busy;
        _minBetInput.Editable = !busy;
        _startingChipsInput.Editable = !busy;
        if (CloseButton is not null) CloseButton.Text = busy ? "Cancel" : "Back";
    }

    private void ShowError(string message)
    {
        _statusLabel.Modulate = new Color(1f, 0.45f, 0.45f);
        _statusLabel.Text = message;
    }
}
