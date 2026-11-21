using Godot;

namespace BlackjackGodot;

/// <summary>Audio and display settings. Changes apply right away and are saved on close.</summary>
public partial class SettingsPanel : OverlayPanel
{
    private HSlider _volumeSlider = null!;
    private Label _volumeValueLabel = null!;
    private CheckBox _fullscreenCheck = null!;

    public override void _Ready()
    {
        base._Ready();
        _volumeSlider = GetNode<HSlider>("%VolumeSlider");
        _volumeValueLabel = GetNode<Label>("%VolumeValueLabel");
        _fullscreenCheck = GetNode<CheckBox>("%FullscreenCheck");

        _volumeSlider.ValueChanged += value =>
        {
            UserSettings.MasterVolume = (float)value;
            _volumeValueLabel.Text = $"{Mathf.RoundToInt(value * 100)}%";
            UserSettings.Apply();
        };
        _fullscreenCheck.Toggled += on =>
        {
            UserSettings.Fullscreen = on;
            UserSettings.Apply();
        };
        Closed += UserSettings.Save;
    }

    public override void Open()
    {
        _volumeSlider.SetValueNoSignal(UserSettings.MasterVolume);
        _volumeValueLabel.Text = $"{Mathf.RoundToInt(UserSettings.MasterVolume * 100)}%";
        _fullscreenCheck.SetPressedNoSignal(UserSettings.Fullscreen);
        base.Open();
    }
}
