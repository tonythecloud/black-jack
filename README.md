This is a blackjack application for Datacomm class. 

Jorge, Eysen and Anthony are the integrators of the app

# Play from the terminal

Run the game from the repository root:

```bash
dotnet run --project src/Datacomm/Datacomm.csproj
```

Enter a name and a bet, then choose Hit or Stand during your turn. The dealer draws until reaching 17. A win returns the bet plus equal winnings, a tie returns the bet, and a loss forfeits it. Choose whether to play another round after each result.

# TODO
## Logic -- Anthony (core-dev branch)
### Normal classes
- Hand class
- Dealer class 
- Game class

### Connection classes 
- Player

## Gdot engine integration
- Integrate the game logic with the Godot engine