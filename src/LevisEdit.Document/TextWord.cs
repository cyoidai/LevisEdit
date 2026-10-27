using System.Collections.Specialized;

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

    /// <summary>Gets or sets the text content of this word.</summary>
    public string Text
    {
        get => _text;
        set => _text = value;
    }

    public override TextWord Slice(int start)
    {
        string text = _text.Substring(start);
        return new TextWord(text, _style);
    }

    public override TextWord Slice(int start, int length)
    {
        if (length > _text.Length)
        {
            throw new Exception($"Substring length {length} is invalid for full length {_text.Length}");
        }
        string text = _text.Substring(start, length);
        return new TextWord(text, _style);
    }

    /// <summary>Returns the length of <see cref="Text"/></summary>
    public override int Length => _text.Length;
    /// <summary>Alias of <see cref="Text"/></summary>
    public override string ToString() => _text;
}
