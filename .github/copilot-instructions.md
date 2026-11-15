# Copilot instructions for this repository

## Project overview

This repository is a small C# blackjack domain-model project for a Datacomm class assignment. The README describes it as a blackjack application and notes that Jorge, Eysen, and Anthony are the integrators of the app.

The project is intentionally simple and is not organized as a large application with controllers, services, or a UI layer. The core behavior lives in the model classes under `BlackJack.core/`:

- `Card` + `Suit`/`Rank`: represents a single card and its blackjack value logic.
- `Deck`: creates a full 52-card deck, shuffles it, and draws cards from the top.
- `Hand`: represents a player/dealer hand and computes the hand total while converting aces appropriately.
- `Player`: tracks the player's name, bankroll, and hand state.
- `Dealer`: currently a placeholder for dealer-related logic; keep additions aligned with the same simple domain-model style.

The big-picture design is a single, self-contained game model rather than a layered architecture. Future changes should fit that style unless the repository grows into a larger application structure.

## Build, test, and lint commands

This repository does not currently contain a `.sln`, `.csproj`, test project, or lint configuration. There are no checked-in build/test/lint commands to run from the repository root at the moment.

If a .NET project is added later, the standard commands are:

- Build: `dotnet build`
- Run all tests: `dotnet test`
- Run one test by name: `dotnet test --filter "Name~<TestName>"`
- Run one test in a specific project: `dotnet test path/to/Project.Tests.csproj --filter "Name~<TestName>"`

If no `.csproj` exists, do not invent project-specific scripts or tooling; the repo currently has no formal build/test pipeline to validate against.

## High-level architecture and coding patterns

- This project is a domain-model exercise, not a framework application. Keep changes centered on game logic and entity behavior rather than introducing unrelated infrastructure.
- Game state is represented with plain C# classes and enums, not database models or service layers.
- `Suit` and `Rank` are strongly typed enums, which is the repository's established pattern for card identity and value.
- `Deck` is the source of truth for the card pool. Newly created decks are unshuffled and contain all 52 standard cards.
- `Hand` owns card collection logic and computes blackjack totals with Ace adjustment logic. This is the main rules engine in the project.
- `Player` is responsible for bankroll and hand progression, including betting flow and split/double-down-related state.
- Keep naming aligned with the existing domain vocabulary (`Deck`, `Hand`, `DrawCard`, `GetBlackjackValue`, `GetBlackJackValue`) instead of introducing unrelated naming conventions.

## Key conventions specific to this codebase

- Prefer straightforward C# object modeling over abstraction layers or dependency injection patterns.
- Use mutable `List<T>` collections for deck and hand state; this codebase currently models game state as simple in-memory objects.
- Preserve the existing domain vocabulary and class responsibilities instead of splitting logic across unrelated files.
- Card value logic should stay close to the card/hand classes rather than being pushed into a separate utility or service.
- `Deck.DrawCard()` removes the last card from the list to model drawing from the top of the deck.
- `Hand` creation deals two cards immediately because blackjack hands begin with two cards.
- Keep additions educational and assignment-friendly: small domain logic changes are preferred over large architectural rewrites.

## Working style for this repo

- When adding features, match the existing plain C# model style rather than introducing framework conventions that are not already present.
- If a change affects blackjack rules (ace handling, hand totals, betting logic, card values), update the relevant domain model class and keep the logic local to that class.
- This repo does not currently include testing infrastructure, so validate changes with the smallest available .NET command when a project is added; otherwise, prefer careful reasoning and local compilation checks if a project exists.

## Repository-specific notes

- The project folder is named `BlackJack.core` with a nonstandard capitalization pattern; preserve that naming when creating or updating files in the repository.
- There are no AI assistant instruction files or custom rules in the repo at the time of this writing, so keep this file as the central guidance for future Copilot sessions.
