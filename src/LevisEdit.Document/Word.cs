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
    /// Gets the textual length of this word. For non-textual words, we assume
    /// a length of 1.
    /// </summary>
    public int Length { get; }
}

public class BaseWord<TStyle> : IWord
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
    public virtual int Length => 1;
}
