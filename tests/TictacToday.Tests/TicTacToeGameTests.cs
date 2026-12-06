using TictacToday.Core;
using Xunit;

namespace TictacToday.Tests;

public sealed class TicTacToeGameTests
{
    [Fact]
    public void Play_detects_human_and_computer_wins()
    {
        var humanWin = Play(
            (Player.Human, 0), (Player.Computer, 3),
            (Player.Human, 1), (Player.Computer, 4),
            (Player.Human, 2));
        var computerWin = Play(
            (Player.Human, 3), (Player.Computer, 0),
            (Player.Human, 4), (Player.Computer, 1),
            (Player.Human, 8), (Player.Computer, 2));

        Assert.Equal(GameOutcome.HumanWon, humanWin.Outcome);
        Assert.Equal(GameOutcome.ComputerWon, computerWin.Outcome);
    }

    [Fact]
    public void Play_detects_draw()
    {
        var state = Play(
            (Player.Human, 0), (Player.Computer, 4),
            (Player.Human, 8), (Player.Computer, 2),
            (Player.Human, 6), (Player.Computer, 3),
            (Player.Human, 5), (Player.Computer, 7),
            (Player.Human, 1));

        Assert.Equal(GameOutcome.Draw, state.Outcome);
        Assert.Empty(TicTacToeGame.GetLegalMoves(state));
    }

    [Fact]
    public void Play_rejects_occupied_cells_and_moves_after_game_end()
    {
        var state = TicTacToeGame.Play(TicTacToeGame.NewGame(), 0, Player.Human);

        Assert.Throws<InvalidOperationException>(() => TicTacToeGame.Play(state, 0, Player.Computer));

        var finished = Play(
            (Player.Human, 0), (Player.Computer, 3),
            (Player.Human, 1), (Player.Computer, 4),
            (Player.Human, 2));
        Assert.Throws<InvalidOperationException>(() => TicTacToeGame.Play(finished, 8, Player.Computer));
    }

    [Fact]
    public void Play_rejects_wrong_turn_and_out_of_range_cells()
    {
        var state = TicTacToeGame.NewGame();

        Assert.Throws<InvalidOperationException>(() => TicTacToeGame.Play(state, 0, Player.Computer));
        Assert.Throws<ArgumentOutOfRangeException>(() => TicTacToeGame.Play(state, 9, Player.Human));
    }

    private static GameState Play(params (Player Player, int Cell)[] moves)
    {
        var state = TicTacToeGame.NewGame();
        foreach (var move in moves)
        {
            state = TicTacToeGame.Play(state, move.Cell, move.Player);
        }

        return state;
    }
}
