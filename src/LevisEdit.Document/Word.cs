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
    protected uint _id = 0;
    public uint Id
    {
        get => _id;
        set => _id = value;
    }
}
