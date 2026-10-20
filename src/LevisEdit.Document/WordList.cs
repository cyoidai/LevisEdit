using System.Collections;
using System.Text;

namespace LevisEdit.Document;

public struct WordPosition
{
    public WordPosition()
        : this(0, 0)
    {}
    public WordPosition(int index, int offset)
    {
        Index = index;
        Offset = offset;
    }
    public int Index { get; set; }
    public int Offset { get; set; }
    public override readonly string ToString()
        => $"index: {Index}, offset: {Offset}";
}

/// <summary>
/// This class is the data structure that maintains the words of a document.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    private readonly LinkedList<IWord> _words = [];
    private int _length = 0;

    public WordList()
    {}

    public void Add(IWord word) => Append(word);
    public void Append(IWord word)
    {
        _words.AddLast(word);
        if (word is TextWord textWord)
            _length += textWord.Text.Length;
        else
            ++_length;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void AppendText(string text, TextStyle? style = null)
    {
        IWord? lastWord = _words.Last?.Value;
        if (lastWord is TextWord lastTextWord && lastTextWord.Style == style)
            lastTextWord.Text += text;
        else
            _words.AddLast(new TextWord(text, style));
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Insert(int index, IWord word)
        => Replace(index, 0, word);

    private WordPosition PositionFromIndex(int index)
    {
        WordPosition pos = new();
        LinkedListNode<IWord>? node = _words.First;
        while (index > 0 && node is not null)
        {
            if (node.Value is TextWord textWord)
            {
                if (index < textWord.Text.Length)
                {
                    pos.Offset = index;
                    index -= index;
                    break;
                }
                index -= textWord.Text.Length;
            }
            else
                index -= 1;
            ++pos.Index;
            node = node.Next;
        }
        if (index == 0)
            return pos;
        throw new IndexOutOfRangeException($"Cannot find word position of index {index}");
    }

    private void Merge()
    {
        throw new NotImplementedException();
    }

    public IList<IWord> Slice(int index, int offset)
    {
        List<IWord> words = [];
        WordPosition start = PositionFromIndex(index);
        // WordPosition end = PositionFromIndex(index + offset);
        LinkedListNode<IWord> node = At(start.Index);
        while (offset > 0 && node is not null)
        {
            if (node.Value is TextWord textWord)
            {
                Math.Min(offset, textWord.Text.Length);
                // textWord.Text.Substring(start.Offset, )
            }
        }
        return words;
    }

    public void Replace(int index, int length, IWord word)
        => throw new NotImplementedException();

    private LinkedListNode<IWord> At(int index)
    {
        LinkedListNode<IWord>? node = _words.First;
        while (index > 0 && node is not null)
        {
            node = node.Next;
            --index;
        }
        if (node is not null)
            return node;
        throw new IndexOutOfRangeException();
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
        Changed?.Invoke(this, EventArgs.Empty);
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
            AppendText(value);
        }
    }

    public event EventHandler<EventArgs>? Changed;

    public int Length => _length;
    public int Count => _words.Count;
    public IEnumerator<IWord> GetEnumerator() => _words.GetEnumerator();
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
}
