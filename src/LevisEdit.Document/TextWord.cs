namespace LevisEdit.Document;

/// <summary>
/// This class represents a word in a Levis document that contains textual
/// and styling information for that text.
/// </summary>
public partial class TextWord : BaseWord
{
    private string _text;
    private uint _styleId;

    public TextWord(TextStyle style)
        : this(string.Empty, style)
    {}
    public TextWord(string content, TextStyle style)
    {
        _text = content;
        _styleId = style.Id;
    }

    /// <summary>Gets or sets the text content of this word</summary>
    public string Text
    {
        get => _text;
        set => _text = value;
    }

    /// <summary>Gets or sets the style used by this word</summary>
    public uint StyleId
    {
        get => _styleId;
        set => _styleId = value;
    }

    /// <summary>Alias of <see cref="Text"/></summary>
    public override string ToString() => _text;
}
