namespace LevisEdit.Document;

/// <summary>
/// This class represents a word in a Levis document that contains textual
/// and styling information for that text.
/// </summary>
public class TextWord : BaseWord<TextStyle>
{
    private string _text;

    public TextWord()
        : this(string.Empty, null)
    {}
    public TextWord(string text)
        : this(text, null)
    {}
    public TextWord(string text, TextStyle? style)
        : base(style)
    {
        _text = text;
    }

    /// <summary>Gets or sets the text content of this word</summary>
    public string Text
    {
        get => _text;
        set => _text = value;
    }

    /// <summary>Alias of <see cref="Text"/></summary>
    public override string ToString() => _text;
    /// <summary>Returns the length of <see cref="Text"/></summary>
    public override int Length => _text.Length;
}
