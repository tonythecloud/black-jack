using System.Linq;
using System.Net;
using Godot;

namespace BlackjackGodot;

public enum SessionRole { None, Host, Client }

/// <summary>Why hosting or joining failed. The UI picks its message from this.</summary>
public enum SessionError { None, ConnectionFailed, InvalidCode, RoomFull, Timeout }

/// <summary>What the host chooses before creating a room.</summary>
public sealed record HostOptions(string PlayerName, int MaxPlayers, int MinBet, int StartingChips);

/// <summary>What a player types to join a room.</summary>
public sealed record JoinOptions(string PlayerName, string RoomCode);

/// <summary>The answer from the network layer after a host or join attempt.</summary>
public sealed record SessionResult(SessionError Error, string Message, string RoomCode = "")
{
    public bool Success => Error == SessionError.None;

    public static SessionResult Ok(string roomCode) => new(SessionError.None, "", roomCode);
    public static SessionResult Fail(SessionError error, string message) => new(error, message);
}

/// <summary>
/// With plain TCP sockets the "room code" is the host's address: "192.168.1.20" or "192.168.1.20:5000".
/// </summary>
public static class RoomCode
{
    public static bool TryParse(string code, out string host, out int port)
    {
        host = "";
        port = GameSession.DefaultPort;

        string[] parts = code.Trim().Split(':');
        if (parts.Length > 2 || parts[0] == "")
            return false;

        if (parts.Length == 2 && (!int.TryParse(parts[1], out port) || port < 1 || port > 65535))
            return false;

        host = parts[0];
        if (host == "localhost")
            return true;

        // IPAddress.TryParse alone accepts "5" as 0.0.0.5, so also require four parts.
        return host.Split('.').Length == 4 && IPAddress.TryParse(host, out _);
    }

    /// <summary>This computer's address on the Wi-Fi/LAN, which other players type to join.</summary>
    public static string LanAddress()
    {
        return IP.GetLocalAddresses()
            .Where(a => a.Split('.').Length == 4 && !a.StartsWith("127.") && !a.StartsWith("192.168.122."))
            .OrderByDescending(a => a.StartsWith("192.168."))
            .FirstOrDefault() ?? "127.0.0.1";
    }
}
