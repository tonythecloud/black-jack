using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace BlackjackGodot;

/// <summary>
/// Newline-delimited JSON (NDJSON) protocol for Socket Jack 21 TCP multiplayer.
/// Host is authoritative: clients send intent (Bet, Hit, Stand, Split) and
/// the host broadcasts sanitized TableSnapshot updates to every device.
/// </summary>
public static class NetworkJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        DefaultIgnoreCondition = JsonIgnoreCondition.WhenWritingNull,
        Converters = { new JsonStringEnumConverter() }
    };

    public static string SerializeLine<T>(T payload) =>
        JsonSerializer.Serialize(payload, Options);

    public static T? Deserialize<T>(string json) =>
        JsonSerializer.Deserialize<T>(json, Options);
}

public static class ClientMessageTypes
{
    public const string Hello = "hello";
    public const string BetChip = "bet_chip";
    public const string ClearBet = "clear_bet";
    public const string Hit = "hit";
    public const string Stand = "stand";
    public const string Split = "split";
    public const string Leave = "leave";
}

public static class ServerMessageTypes
{
    public const string Welcome = "welcome";
    public const string LobbyState = "lobby_state";
    public const string StartGame = "start_game";
    public const string TableSnapshot = "table_snapshot";
    public const string RoomClosed = "room_closed";
}

public sealed class ClientMessage
{
    public string Type { get; set; } = "";
    public string? PlayerName { get; set; }
    public int ChipValue { get; set; }
}

public sealed class ServerMessage
{
    public string Type { get; set; } = "";
    public bool Accepted { get; set; }
    public int AssignedSeatIndex { get; set; } = -1;
    public SessionError Error { get; set; } = SessionError.None;
    public string? Message { get; set; }
    public LobbyStateDto? Lobby { get; set; }
    public TableSnapshotDto? Snapshot { get; set; }
    public string? Reason { get; set; }
}

public sealed class LobbyPlayerDto
{
    public int SeatIndex { get; set; }
    public string Name { get; set; } = "";
    public bool IsHost { get; set; }
}

public sealed class LobbyStateDto
{
    public string RoomCode { get; set; } = "";
    public int MaxPlayers { get; set; }
    public int MinBet { get; set; }
    public int StartingChips { get; set; }
    public List<LobbyPlayerDto> Players { get; set; } = [];
}

public sealed class CardDto
{
    public Suit Suit { get; set; }
    public Rank Rank { get; set; }
    public bool FaceDown { get; set; }
}

public sealed class OutcomeDto
{
    public HandOutcome Outcome { get; set; }
    public int Payout { get; set; }
    public string Label { get; set; } = "";
}

public sealed class SeatSnapshotDto
{
    public int SeatIndex { get; set; }
    public bool IsOccupied { get; set; }
    public string PlayerName { get; set; } = "";
    public int Money { get; set; }
    public int PendingBet { get; set; }
    public int ActiveHandIndex { get; set; }
    public bool IsParticipatingInRound { get; set; }
    public List<List<CardDto>> Hands { get; set; } = [];
    public List<int> HandBets { get; set; } = [];
    public List<OutcomeDto?> HandOutcomes { get; set; } = [];
}

public sealed class TableSnapshotDto
{
    public TablePhase Phase { get; set; } = TablePhase.Betting;
    public int ActiveSeatIndex { get; set; } = -1;
    public bool DealerHoleCardHidden { get; set; } = true;
    public int DeckCount { get; set; }
    public string StatusMessage { get; set; } = "";
    public List<CardDto> DealerCards { get; set; } = [];
    public List<SeatSnapshotDto> Seats { get; set; } = [];
    public bool CanStartRound { get; set; }
    public bool CanSplitActiveHand { get; set; }
}
