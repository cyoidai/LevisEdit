namespace LevisEdit.UI.Base;

public record struct TextSelectionState(int CaretIndex, int SelectionStart, int SelectionEnd)
{
    public int NormalizedStart = Math.Min(SelectionStart, SelectionEnd);
    public int NormalizedEnd = Math.Max(SelectionStart, SelectionEnd);
    public readonly bool HasSelection => SelectionStart != SelectionEnd;
}
