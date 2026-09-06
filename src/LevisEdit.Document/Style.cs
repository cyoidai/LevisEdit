namespace LevisEdit.Document;

public interface IStyle
{
    /// <summary>
    /// Gets or sets the unique identifier for this style within this document.
    /// </summary>
    public uint Id { get; set; }
    /// <summary>
    /// Gets or sets a user-defined name for this style.
    /// </summary>
    public string Name { get; set; }
}

public class BaseStyle : IStyle
{
    protected uint m_id = 0;
    protected string m_name;
    public BaseStyle(string name)
    {
        m_name = name;
    }
    public uint Id
    {
        get => m_id;
        set => m_id = value;
    }
    public string Name
    {
        get => m_name;
        set => m_name = value;
    }
    /// <summary>Alias of <see cref="Name"/></summary>
    public override string ToString() => m_name;
}
