namespace LevisEdit.Document;

/// <summary>
/// This class represents a word in a Levis document that contains textual
/// and styling information for that text.
/// </summary>
public class TextWord : BaseWord<TextStyle>
{
    private string _text;

    public TextWord()
        : this(string.Empty, default)
    {}
    public TextWord(TextStyle style)
        : this(string.Empty, style)
    {}
    public TextWord(string content, TextStyle? style)
        : base(style)
    {
        _text = content;
    }

    /// <summary>Gets or sets the text content of this word</summary>
    public string Text
    {
        get => _text;
        set => _text = value;
    }

    /// <summary>Alias of <see cref="Text"/></summary>
    public override string ToString() => _text;
}
