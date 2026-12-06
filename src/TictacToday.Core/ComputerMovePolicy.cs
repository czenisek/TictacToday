namespace TictacToday.Core;

public sealed record ComputerMoveDecision(
    int CellIndex,
    bool AttemptedIntentionalBlunder,
    bool ChoseSuboptimalMove);

public sealed class ComputerMovePolicy
{
    private readonly Random _random;

    public ComputerMovePolicy(Random? random = null, double intentionalBlunderProbability = 0.20)
    {
        if (double.IsNaN(intentionalBlunderProbability) ||
            intentionalBlunderProbability < 0 ||
            intentionalBlunderProbability > 1)
        {
            throw new ArgumentOutOfRangeException(
                nameof(intentionalBlunderProbability),
                "The intentional blunder probability must be between 0 and 1.");
        }

        _random = random ?? Random.Shared;
        IntentionalBlunderProbability = intentionalBlunderProbability;
    }

    public double IntentionalBlunderProbability { get; }

    public ComputerMoveDecision ChooseMove(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome != GameOutcome.InProgress || state.CurrentPlayer != Player.Computer)
        {
            throw new InvalidOperationException("A computer move can only be chosen during the computer's turn.");
        }

        var scoredMoves = TicTacToeGame.GetLegalMoves(state)
            .Select(cell => (Cell: cell, Score: TicTacToeGame.EvaluateComputerMove(state, cell)))
            .ToArray();
        var bestScore = scoredMoves.Max(move => move.Score);
        var worstScore = scoredMoves.Min(move => move.Score);
        var attemptBlunder = _random.NextDouble() < IntentionalBlunderProbability;
        var targetScore = attemptBlunder ? worstScore : bestScore;
        var candidates = scoredMoves.Where(move => move.Score == targetScore).ToArray();
        var selected = candidates[_random.Next(candidates.Length)];

        return new ComputerMoveDecision(
            selected.Cell,
            attemptBlunder,
            selected.Score < bestScore);
    }
}
