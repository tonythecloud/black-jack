# Blackjack.Core.Tests

This xUnit test project checks the five uploaded classes: Card, Deck, Hand, Player, Dealer. It does not need Godot or any changes to Program.cs.

## Project layout

```
src/
└── Datacomm/
    ├── Datacomm.csproj
    ├── Program.cs
    └── BlackJack.core/
tests/
└── Blackjack.Core.Tests/
    ├── Blackjack.Core.Tests.csproj
    └── *Tests.cs
```

The test project is separate from the app project, so its sources are not compiled into the application.

## Run

From the repository root, build the app and run the tests:

```bash
dotnet build src/Datacomm/Datacomm.csproj
dotnet test tests/Blackjack.Core.Tests/Blackjack.Core.Tests.csproj
```

## Scope and limitations

- Tests match the *uploaded* five classes, including the current `Dealer(Deck)` constructor and `Player.Split(int)` behavior.
- Split tests check what the current code does, not all official Blackjack split restrictions.
- Shuffle tests check card preservation, not whether a random permutation differs from the previous order.
- `BlackjackGame` is not included or tested because its code was not provided. If your existing `BlackjackGame.cs` or `Program.cs` has compile errors, the referenced Datacomm project must be fixed before tests can run.
- NuGet package restore requires internet access on the first run.
