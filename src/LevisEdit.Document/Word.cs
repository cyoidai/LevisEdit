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
