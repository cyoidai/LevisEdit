namespace LevisEdit.Document;

/// <summary>
/// This class is the in-memory representation of a Levis document.
/// </summary>
public class LevisDocument
{
    private uint m_wordIdCounter = 0;
    private uint m_styleIdCounter = 0;
    private readonly List<List<uint>> m_rows = [];
    private readonly Dictionary<uint, IWord> m_wordMap = new();
    private readonly Dictionary<uint, IStyle> m_styleMap = new();

    /// <summary>
    /// Creates a new blank Levis document.
    /// </summary>
    public LevisDocument()
    {}

    public void Append(TextWord word)
    {
        if (m_rows.Count == 0)
            m_rows.Add(new List<uint>());
        word.Id = ++m_wordIdCounter;
        m_rows.Last().Add(word.Id);
        m_wordMap.Add(word.Id, word);
    }

    public void AddStyle(IStyle style)
    {
        uint styleId = ++m_styleIdCounter;
        style.Id = styleId;
        m_styleMap.Add(style.Id, style);
    }

    public IReadOnlyCollection<IWord> Words => m_wordMap.Values;
    public IReadOnlyCollection<IStyle> Styles => m_styleMap.Values;
}
