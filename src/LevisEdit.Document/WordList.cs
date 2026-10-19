using System.Collections;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that maintains the words of a document.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    public readonly LinkedList<IWord> Words = new LinkedList<IWord>();

    public WordList()
    {}

    public void Append(IWord word) => Add(word);
    public void Add(IWord word, LinkedListNode<IWord>? prev = null)
    {
        if (prev != null)
        {
            Words.AddAfter(prev, word);
            Changed?.Invoke(this, EventArgs.Empty);
        }
        else
        {
            Words.AddFirst(word);
        }
    }

    public void Insert(int index, IWord word)
    {
        
    }

    /// <summary>
    /// Removes all references to a given style from all words and sets
    /// <see cref="IWord.Style"/> to null.
    /// </summary>
    /// <param name="style">The style to remove</param>
    public void RemoveStyle(IStyle style)
    {
        foreach (IWord word in Words)
            if (word.Style is not null)
                if (word.Style.Id == style.Id)
                    word.Style = null;
    }

    public void Clear()
    {
        Words.Clear();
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
            foreach (IWord word in Words)
                sb.Append(word.ToString());
            return sb.ToString();
        }
        set
        {
            Clear();
            Words.AddFirst(new TextWord(value));
            Changed?.Invoke(this, EventArgs.Empty);
        }
    }

    private int GetTotalTextLength()
    {
        int length = 0;
        foreach (IWord word in Words) length += word.GetLength;
        return length;
    }

    public event EventHandler<EventArgs>? Changed;

    public IEnumerator<IWord> GetEnumerator() => Words.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
