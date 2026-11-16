# Copilot instructions for this repository

## Project overview

This repository is a small C# blackjack domain-model project for a Datacomm class assignment. The implementation is intentionally simple: it is a model-first blackjack engine with plain C# classes and enums, not a layered app with controllers, services, or UI abstraction.

The actual game logic lives in `src/Datacomm/BlackJack.core/`:

- `Cards.cs`: `Suit`, `Rank`, and `Card` values; blackjack value logic lives here (`GetBlackjackValue`).
- `Deck.cs`: creates a standard 52-card deck, shuffles it, and draws from the top of the deck by removing the last item.
- `Hand.cs`: maintains a hand's cards and computes the total while adjusting aces as needed.
- `Player.cs`: bankroll, betting, and split-hand state; this is where the player-facing game state is modeled.
- `Dealer.cs`: owns the dealer deck and round lifecycle (`StartRound`, `EndRound`).
- `BlackJackGame.cs`: coordinates the current round, player bet placement, and pot tracking.

The README also notes a planned Godot integration, but the current implementation is still the domain-model core. Keep future changes aligned with that model-first style unless the project grows beyond this assignment.

## Build, test, and lint commands

This repo does have a .NET test project and app project, so use the standard .NET commands instead of inventing repo-specific scripts.

- Build the app: `dotnet build src/Datacomm/Datacomm.csproj`
- Run all tests: `dotnet test tests/Blackjack.Core.Tests/Blackjack.Core.Tests.csproj`
- Run a single test by name: `dotnet test tests/Blackjack.Core.Tests/Blackjack.Core.Tests.csproj --filter "Name~Deck"`
- Run a single test class or fully qualified name: `dotnet test tests/Blackjack.Core.Tests/Blackjack.Core.Tests.csproj --filter "FullyQualifiedName~Blackjack.Core.Tests.DeckTests"`

There is no separate lint configuration in this repo at the moment, so do not add extra tooling unless the project explicitly gains a lint setup.

## High-level architecture

- The repo is centered on a single model, not an application framework. Game state is kept in in-memory C# objects rather than databases, repositories, or service layers.
- `Deck` is the canonical card source. New decks are unshuffled and contain all 52 standard cards.
- `Hand` is the main rules engine for blackjack totals and ace conversion. Most scoring logic should stay near this class.
- `Player` and `Dealer` model round state around the deck and hand rules rather than introducing separate managers or controllers.
- `BlackJackGame` is the coordinator for bet placement and current round flow, but it does not replace the core model classes.
- The project is intentionally small and educational. Keep changes focused on rules and domain state instead of broad architecture changes.

## Key conventions specific to this codebase

- Preserve the repository's naming conventions and folder casing, especially `BlackJack.core`.
- Keep logic local to the model classes that own the concept. Do not move blackjack rules into unrelated utility classes or UI-layer code.
- Prefer simple `List<T>` collections and mutable in-memory state; this project does not use dependency injection, repositories, or complex persistence.
- Keep enum-based card identity (`Suit`, `Rank`) and value behavior close to `Card` and `Hand`.
- `Deck.DrawCard()` removes the last card from the list to represent drawing from the top of the deck.
- `Hand` instances are created with two cards immediately upon construction from a `Deck`.
- Preserve established domain vocabulary such as `DrawCard`, `GetBlackjackValue`, `GetBlackJackValue`, `StartNewHand`, and `Bet` instead of introducing unrelated naming patterns.
- When changing behavior around splits, betting, ace handling, deck lifecycle, or hand totals, update the relevant domain model class rather than layering in new infrastructure.

## Test project conventions

- The test suite lives under `tests/Blackjack.Core.Tests/` and targets xUnit.
- The project references the main assembly via `ProjectReference` and is intended to validate the game model behaviors directly.
- Keep tests focused on the model’s actual blackjack rules and edge cases, not on framework behavior.
