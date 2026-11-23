using Godot;

namespace BlackjackGodot;

/// <summary>
/// Local preferences saved to user://settings.cfg (Godot's per-user data folder).
/// Only harmless preferences: no passwords, no payment data.
/// </summary>
public static class UserSettings
{
    private const string FilePath = "user://settings.cfg";

    public static string PlayerName { get; set; } = "";
    public static string LastRoomCode { get; set; } = "";
    public static float MasterVolume { get; set; } = 0.8f;   // 0.0 to 1.0
    public static bool Fullscreen { get; set; }

    public static void Load()
    {
        var config = new ConfigFile();
        if (config.Load(FilePath) != Error.Ok)
            return;   // first run: keep the defaults

        PlayerName = config.GetValue("player", "name", "").AsString();
        LastRoomCode = config.GetValue("player", "last_room", "").AsString();
        MasterVolume = config.GetValue("audio", "master", 0.8f).AsSingle();
        Fullscreen = config.GetValue("display", "fullscreen", false).AsBool();
    }

    public static void Save()
    {
        var config = new ConfigFile();
        config.SetValue("player", "name", PlayerName);
        config.SetValue("player", "last_room", LastRoomCode);
        config.SetValue("audio", "master", MasterVolume);
        config.SetValue("display", "fullscreen", Fullscreen);
        config.Save(FilePath);
    }

    /// <summary>Applies volume and window mode to the running game.</summary>
    public static void Apply()
    {
        int master = AudioServer.GetBusIndex("Master");
        AudioServer.SetBusVolumeDb(master, Mathf.LinearToDb(MasterVolume));
        AudioServer.SetBusMute(master, MasterVolume <= 0.001f);

        DisplayServer.WindowSetMode(Fullscreen
            ? DisplayServer.WindowMode.Fullscreen
            : DisplayServer.WindowMode.Windowed);
    }
}
