namespace LevisEdit.Document;

/// <summary>
/// This class holds styling information for textual information.
/// </summary>
public class TextStyle : BaseStyle
{
    public double FontSize { get; set; } = 12.0;

    public TextStyle(string name)
        : base(name)
    {}
}
