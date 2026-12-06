namespace TictacToday.Core;

public static class CommentaryComposer
{
    public static string ForMove(GameState state, int cellIndex, Player mover, bool intentionalBlunder = false)
    {
        ArgumentNullException.ThrowIfNull(state);

        if (state.Outcome == GameOutcome.HumanWon)
        {
            return "You got three in a row. Nicely played!";
        }

        if (state.Outcome == GameOutcome.ComputerWon)
        {
            return "Three in a row for me this time. Want another round?";
        }

        if (state.Outcome == GameOutcome.Draw)
        {
            return "A draw. We kept each other on our toes.";
        }

        var position = PositionName(cellIndex);
        if (mover == Player.Human)
        {
            return cellIndex == 4
                ? "Center is a strong choice. I'll have to think carefully."
                : $"You picked the {position}. I'm watching those lines.";
        }

        if (intentionalBlunder)
        {
            return $"I'll try the {position}. Maybe that gives you an opening.";
        }

        return cellIndex == 4
            ? "I'll take the center and keep my options open."
            : $"I'm taking the {position}. What will you do next?";
    }

    private static string PositionName(int cellIndex) => cellIndex switch
    {
        0 => "top-left corner",
        1 => "top edge",
        2 => "top-right corner",
        3 => "left edge",
        4 => "center",
        5 => "right edge",
        6 => "bottom-left corner",
        7 => "bottom edge",
        8 => "bottom-right corner",
        _ => throw new ArgumentOutOfRangeException(nameof(cellIndex))
    };
}
