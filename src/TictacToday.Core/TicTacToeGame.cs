namespace TictacToday.Core;

public static class TicTacToeGame
{
    public const int BoardSize = 9;

    private static readonly int[][] WinningLines =
    [
        [0, 1, 2],
        [3, 4, 5],
        [6, 7, 8],
        [0, 3, 6],
        [1, 4, 7],
        [2, 5, 8],
        [0, 4, 8],
        [2, 4, 6]
    ];

    public static GameState NewGame() =>
        new(Enumerable.Repeat(Mark.Empty, BoardSize).ToArray(), Player.Human, GameOutcome.InProgress);

    public static GameState Play(GameState state, int cellIndex, Player player)
    {
        ArgumentNullException.ThrowIfNull(state);

        if ((uint)cellIndex >= BoardSize)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), "Choose a cell from 0 to 8.");
        }

        if (state.Outcome != GameOutcome.InProgress)
        {
            throw new InvalidOperationException("The game has already ended.");
        }

        if (state.CurrentPlayer != player)
        {
            throw new InvalidOperationException($"It is {state.CurrentPlayer}'s turn.");
        }

        var cells = state.CopyCells();
        if (cells[cellIndex] != Mark.Empty)
        {
            throw new InvalidOperationException("That cell is already occupied.");
        }

        cells[cellIndex] = MarkFor(player);
        var outcome = GetOutcome(cells);
        var nextPlayer = player == Player.Human ? Player.Computer : Player.Human;
        return new GameState(cells, nextPlayer, outcome);
    }

    public static IReadOnlyList<int> GetLegalMoves(GameState state)
    {
        ArgumentNullException.ThrowIfNull(state);

        var moves = new List<int>();
        for (var index = 0; index < BoardSize; index++)
        {
            if (state.Cells[index] == Mark.Empty)
            {
                moves.Add(index);
            }
        }

        return moves.AsReadOnly();
    }

    public static int EvaluateComputerMove(GameState state, int cellIndex)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome != GameOutcome.InProgress || state.CurrentPlayer != Player.Computer)
        {
            throw new InvalidOperationException("A computer move can only be evaluated during the computer's turn.");
        }

        if ((uint)cellIndex >= BoardSize || state.Cells[cellIndex] != Mark.Empty)
        {
            throw new ArgumentOutOfRangeException(nameof(cellIndex), "The selected cell is not a legal move.");
        }

        var cells = state.CopyCells();
        cells[cellIndex] = Mark.O;
        return ScorePosition(cells, Player.Human, depth: 1);
    }

    private static int ScorePosition(Mark[] cells, Player playerToMove, int depth)
    {
        var outcome = GetOutcome(cells);
        if (outcome == GameOutcome.ComputerWon)
        {
            return 10 - depth;
        }

        if (outcome == GameOutcome.HumanWon)
        {
            return depth - 10;
        }

        if (outcome == GameOutcome.Draw)
        {
            return 0;
        }

        var isComputerTurn = playerToMove == Player.Computer;
        var bestScore = isComputerTurn ? int.MinValue : int.MaxValue;
        var mark = MarkFor(playerToMove);

        for (var index = 0; index < BoardSize; index++)
        {
            if (cells[index] != Mark.Empty)
            {
                continue;
            }

            cells[index] = mark;
            var score = ScorePosition(cells, isComputerTurn ? Player.Human : Player.Computer, depth + 1);
            cells[index] = Mark.Empty;
            bestScore = isComputerTurn ? Math.Max(bestScore, score) : Math.Min(bestScore, score);
        }

        return bestScore;
    }

    private static GameOutcome GetOutcome(Mark[] cells)
    {
        foreach (var line in WinningLines)
        {
            var first = cells[line[0]];
            if (first != Mark.Empty && first == cells[line[1]] && first == cells[line[2]])
            {
                return first == Mark.X ? GameOutcome.HumanWon : GameOutcome.ComputerWon;
            }
        }

        return cells.All(mark => mark != Mark.Empty) ? GameOutcome.Draw : GameOutcome.InProgress;
    }

    private static Mark MarkFor(Player player) => player == Player.Human ? Mark.X : Mark.O;
}
