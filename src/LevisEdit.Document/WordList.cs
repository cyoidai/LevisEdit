using System.Collections;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that maintains the words of a document.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    private readonly List<IWord> _words = [];

    public WordList()
    {}

    public void Append(IWord word) => Add(word);
    public void Add(IWord word)
    {
        _words.Add(word);
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Removes all references to a given style from all words and sets
    /// <see cref="IWord.Style"/> to null.
    /// </summary>
    /// <param name="style">The style to remove</param>
    public void RemoveStyle(IStyle style)
    {
        foreach (IWord word in _words)
            if (word.Style is not null)
                if (word.Style.Id == style.Id)
                    word.Style = null;
    }

    public void Clear()
    {
        _words.Clear();
        Changed?.Invoke(this, EventArgs.Empty);
    }

    /// <summary>
    /// Shorthand for setting and getting only textual data from the document.
    /// </summary>
    public string Text
    {
        get
        {
            StringBuilder sb = new();
            foreach (IWord word in _words)
                sb.Append(word.ToString());
            return sb.ToString();
        }
        set
        {
            Clear();
            _words.Add(new TextWord(value));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    public event EventHandler<EventArgs>? Changed;

    public IEnumerator<IWord> GetEnumerator() => _words.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
