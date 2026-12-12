using System.Text.Json.Serialization;

namespace LevisEdit.Document;

/// <summary>
/// This interface represents a "word" in a Levis Document. A word is the
/// smallest unit of information in a Levis document.
/// </summary>
[JsonPolymorphic]
[JsonDerivedType(typeof(TextWord), "text")]
public interface IWord
{
    /// <summary>
    /// Gets or sets the style for this word.
    /// </summary>
    public IStyle? Style { get; set; }
    /// <summary>
    /// Gets the textual length of this word. For non-textual words, this should
    /// be 1, with the exception of empty words which should be trimmed.
    /// </summary>
    public int Length { get; }
    /// <summary>
    /// Equivalent to a word whose <see cref="Length"/> is equal to zero.
    /// </summary>
    public bool IsEmpty { get; }
    /// <summary>
    /// Returns a copy of this word that is sliced starting at given index and
    /// continues to the end of the word.
    /// </summary>
    public IWord Slice(int start);
    /// <summary>
    /// Returns a copy of this word that is sliced starting at a given index and
    /// has a specified length.
    /// </summary>
    public IWord Slice(int start, int length);
    /// <summary>
    /// Returns a string representation of the word. This string may be
    /// different from the actual textual content of the word and is mainly used
    /// for debugging and testing purposes.
    /// </summary>
    public string? ToString();
    public IWord Copy();
}

public abstract class BaseWord<TStyle> : IWord
    where TStyle : IStyle
{
    protected TStyle? _style;

    public BaseWord()
    {
        _style = default;
    }

    public BaseWord(TStyle? style)
    {
        _style = style;
    }

    IStyle? IWord.Style
    {
        get => Style;
        set => Style = (TStyle?)value;
    }
    /// <inheritdoc cref="IWord.Style"/>
    public TStyle? Style
    {
        get => _style;
        set => _style = value;
    }
    public abstract int Length { get; }
    public bool IsEmpty => Length == 0;
    public abstract IWord Slice(int start);
    public abstract IWord Slice(int start, int length);
    public abstract IWord Copy();
}
