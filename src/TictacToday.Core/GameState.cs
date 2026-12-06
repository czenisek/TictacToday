using System.Collections.ObjectModel;

namespace TictacToday.Core;

public sealed class GameState
{
    private readonly Mark[] _cells;
    private readonly ReadOnlyCollection<Mark> _readOnlyCells;

    internal GameState(Mark[] cells, Player currentPlayer, GameOutcome outcome)
    {
        _cells = (Mark[])cells.Clone();
        _readOnlyCells = Array.AsReadOnly(_cells);
        CurrentPlayer = currentPlayer;
        Outcome = outcome;
    }

    public IReadOnlyList<Mark> Cells => _readOnlyCells;

    public Player CurrentPlayer { get; }

    public GameOutcome Outcome { get; }

    public int MoveCount => _cells.Count(mark => mark != Mark.Empty);

    internal Mark[] CopyCells() => (Mark[])_cells.Clone();
}
