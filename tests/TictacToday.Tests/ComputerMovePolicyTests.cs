using TictacToday.Core;
using Xunit;

namespace TictacToday.Tests;

public sealed class ComputerMovePolicyTests
{
    [Fact]
    public void Intentional_blunder_attempts_fall_within_requested_probability_range()
    {
        var policy = new ComputerMovePolicy(new Random(318), intentionalBlunderProbability: 0.20);
        var state = CreateBlunderOpportunity();
        const int trials = 10_000;
        var attempts = 0;

        for (var index = 0; index < trials; index++)
        {
            var decision = policy.ChooseMove(state);
            if (decision.AttemptedIntentionalBlunder)
            {
                attempts++;
                Assert.True(decision.ChoseSuboptimalMove);
            }
        }

        var rate = (double)attempts / trials;
        Assert.InRange(rate, 0.10, 0.25);
        Assert.InRange(rate, 0.19, 0.21);
    }

    [Fact]
    public void Intentional_blunder_selects_a_weakest_move_when_one_is_available()
    {
        var policy = new ComputerMovePolicy(new Random(11), intentionalBlunderProbability: 1);
        var state = CreateBlunderOpportunity();
        var decision = policy.ChooseMove(state);
        var selectedScore = TicTacToeGame.EvaluateComputerMove(state, decision.CellIndex);
        var weakestScore = TicTacToeGame.GetLegalMoves(state)
            .Min(cell => TicTacToeGame.EvaluateComputerMove(state, cell));

        Assert.True(decision.AttemptedIntentionalBlunder);
        Assert.True(decision.ChoseSuboptimalMove);
        Assert.Equal(weakestScore, selectedScore);
    }

    [Fact]
    public void Policy_rejects_probabilities_outside_zero_to_one()
    {
        Assert.Throws<ArgumentOutOfRangeException>(() => new ComputerMovePolicy(intentionalBlunderProbability: -0.01));
        Assert.Throws<ArgumentOutOfRangeException>(() => new ComputerMovePolicy(intentionalBlunderProbability: 1.01));
    }

    private static GameState CreateBlunderOpportunity()
    {
        var state = TicTacToeGame.NewGame();
        state = TicTacToeGame.Play(state, 0, Player.Human);
        state = TicTacToeGame.Play(state, 4, Player.Computer);
        return TicTacToeGame.Play(state, 1, Player.Human);
    }
}
