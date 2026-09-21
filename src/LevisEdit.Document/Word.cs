namespace LevisEdit.Document;

/// <summary>
/// This interface represents a "word" in a Levis Document. A word is the
/// smallest unit of information in a Levis document.
/// </summary>
public interface IWord
{
    /// <summary>
    /// Gets or sets the unique identifier for this word in this document.
    /// </summary>
    public uint Id { get; set; }
}

public class BaseWord : IWord
{
    protected uint m_id = 0;
    public uint Id
    {
        get => m_id;
        set => m_id = value;
    }
}

public class WordText : BaseWord
{
    protected string m_text = "";
    public string Text
    {
        get => m_text;
    }

    public WordText(string text)
    {
        m_text = text;
    }
}

public class CharWord : BaseWord
{
    protected char m_text;
    public char Text
    {
        get => m_text;
        set => m_text = value;
    }

    public CharWord(char c)
    {
       Text = c;
    }
}


