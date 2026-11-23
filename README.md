This is a blackjack application for Datacomm class.

Jorge, Eysen and Anthony are the integrators of the app.

# Play from the terminal

Run the console version from the repository root:

```bash
dotnet run --project src/Datacomm/Datacomm.csproj
```

# Play in Godot 4 (.NET / C#, 2D Multi-Seat)

The 2D visual client lives in `godot/` and compiles `src/Datacomm/BlackJack.Core/*.cs` directly (zero duplicated game rules).

## Requirements
- **Godot 4.3+ (.NET edition)** with C# support
- **.NET SDK 8.0 or newer** (`.NET 10` works out of the box)

## How to open and run
1. Open **Godot 4 (.NET)** and click **Import**.
2. Select `godot/project.godot` and open the project.
3. Click **Build** (hammer icon, top-right) or press **F5** to build and run the title screen.
4. Choose **Play Local** to open `scenes/MainTable.tscn`. **Host Game** and **Join Game** continue to their respective lobby flows.
   - *Tip:* If you use Godot 4.4 or 4.5, Godot will prompt or automatically update `Godot.NET.Sdk/4.3.0` in `godot/BlackjackGodot.csproj` to match your editor version.

## What's included in `godot/`
- **5-seat semicircular 2D casino table** (`scenes/MainTable.tscn`, `scenes/SeatView.tscn`) where players can join/leave any seat, place chip bets (`$10`, `$25`, `$50`, `$100`, `$500`), and play **Hit**, **Stand**, and **Split**.
- **Dealer area** with face-down hole card reveal and automatic draw-to-17 settlement (`scripts/RoundRules.cs`).
- **2D assets** (`assets/cards/` with 52 cards + card back, `assets/chips/`, `assets/table/table_bg.png`).
- **Datacomm networking-ready controller** (`scripts/TableController.cs` + `scripts/TableSeatState.cs`): every seat tracks `IsRemote` and `ConnectionId`, and all actions (`SitPlayer`, `LeaveSeat`, `AddBetChip`, `StartRound`, `Hit`, `Stand`, `Split`) go through `TableController` so a TCP/UDP/WebSocket layer can drive remote seats cleanly.