using System.Collections;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that maintains the words of a document.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    private readonly LinkedList<IWord> _words = [];
    private int _length = 0;

    public WordList()
    {}

    /// <inheritdoc cref="Append"/>
    public WordList Add(IWord word) => Append(word);
    /// <summary>
    /// Appends a word to the end of the word list.
    /// </summary>
    /// <param name="word">The word to add.</param>
    public WordList Append(IWord word)
    {
        LinkedListNode<IWord> last = _words.AddLast(word);
        Merge(last.Previous, last);
        _length += word.Length;
        Changed?.Invoke(this, EventArgs.Empty);
        return this;
    }

    public WordList Insert(int index, IWord word)
    {
        if (index == Length)
            return Add(word);
        WordListPosition position = PositionFromIndex(index);
        LinkedListNode<IWord>? left, center, right;
        if (position.Offset > 0)
        {
            left = At(position.Index);
            right = Split(left, position.Offset);
            center = _words.AddAfter(left, word);
        }
        else
        {
            right = At(position.Index);
            center = _words.AddBefore(right, word);
            left = center.Previous;
        }
        _length += word.Length;
        Merge(left, center, right);
        Changed?.Invoke(this, EventArgs.Empty);
        return this;
    }

    public WordList Replace(int index, int length, IWord word)
    {
        Remove(index, length);
        Insert(index, word);
        return this;
    }

    public WordList Remove(int index, int length)
    {
        throw new NotImplementedException();
        WordListPosition position = PositionFromIndex(index);
        LinkedListNode<IWord> word = At(position.Index);
        Changed?.Invoke(this, EventArgs.Empty);
        return this;
    }

    public IList<IWord> Slice(int index, int offset)
    {
        throw new NotImplementedException();
        List<IWord> words = [];
        WordListPosition start = PositionFromIndex(index);
        WordListPosition end = PositionFromIndex(index + offset);
        LinkedListNode<IWord> node = At(start.Index);
        return words;
    }

    private LinkedListNode<IWord> At(int index)
    {
        if (index < 0) throw new IndexOutOfRangeException("Index must be non-negative");
        LinkedListNode<IWord>? node = _words.First;
        int indicesLeft = index;
        while (indicesLeft > 0 && node is not null)
        {
            node = node.Next;
            --indicesLeft;
        }
        if (node is not null)
            return node;
        throw new IndexOutOfRangeException($"Index {index} is not a valid index. Indices must be in [0,{Length - 1}]");
    }

    /// <summary>
    /// Splits a node into two nodes, given an offset value.
    /// </summary>
    /// <param name="node">Node to split</param>
    /// <param name="offset">Index value to split at</param>
    /// <returns>The newly-created right node is returned.</returns>
    /// <exception cref="NotSupportedException"></exception>
    private LinkedListNode<IWord> Split(LinkedListNode<IWord> node, int offset)
    {
        IWord word = node.Value;
        if (word is TextWord textWord)
        {
            string leftText = textWord.Text.Substring(0, offset);
            string rightText = textWord.Text.Substring(offset);
            textWord.Text = leftText;
            return _words.AddAfter(node, new TextWord(rightText, textWord.Style));
        }
        throw new NotSupportedException($"{nameof(Split)} is not a supported operation on ${word.GetType()}");
    }

    /// <summary>
    /// Merges any $n$ number of nodes together into a single node, if possible.
    /// More specifically, this function merges node $n$ into node $n-1$, then
    /// $n-1$ into $n-2$, and so on.
    /// <para>
    /// Considering any $n-1$ merges may be successful, only the first node in
    /// the provided sequence should be considered a valid node.
    /// </para>
    /// </summary>
    /// <param name="nodes">Nodes to merge</param>
    private void Merge(params LinkedListNode<IWord>?[] nodes)
    {
        for (int i = nodes.Length - 2; i >= 0; --i)
            Merge(nodes[i], nodes[i + 1]);
    }

    /// <summary>
    /// Merges the right node into the left node, if possible. Assuming a
    /// successful merge, indicated by a true result, the right node is no
    /// longer a valid node.
    /// </summary>
    /// <param name="left">Left</param>
    /// <param name="right">Right node</param>
    /// <returns>
    /// True if a merge occurred, or false if no merge occurred.
    /// </returns>
    private bool Merge(LinkedListNode<IWord>? left, LinkedListNode<IWord>? right)
    {
        if (left is null || right is null)
            return false;
        IWord leftWord = left.Value;
        IWord rightWord = right.Value;
        if (leftWord is TextWord leftTextWord && rightWord is TextWord rightTextWord)
        {
            if (leftTextWord.Style?.Id == rightTextWord.Style?.Id)
            {
                leftTextWord.Text += rightTextWord.Text;
                _words.Remove(right);
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// Gets the word position of a given index.
    /// </summary>
    /// <param name="index"></param>
    /// <returns></returns>
    /// <exception cref="IndexOutOfRangeException">
    /// Thrown if the index does not exist.
    /// </exception>
    private WordListPosition PositionFromIndex(int index)
    {
        if (IsEmpty) throw new IndexOutOfRangeException("Structure is empty");
        if (index < 0) throw new IndexOutOfRangeException("Index must be non-negative");

        int listIndex = 0;
        int listOffset = 0;
        LinkedListNode<IWord>? node = _words.First!;
        LinkedListNode<IWord> previousNode = node;
        int indicesLeft = index;
        while (indicesLeft > 0 && node is not null)
        {
            IWord word = node.Value;
            if (indicesLeft < word.Length)
            {
                listOffset = indicesLeft;
                indicesLeft -= indicesLeft;
                break;
            }
            indicesLeft -= word.Length;
            ++listIndex;
            previousNode = node;
            node = node.Next;
        }
        if (indicesLeft == 0)
            return new WordListPosition(previousNode, listIndex, listOffset);
        throw new IndexOutOfRangeException($"Cannot find a word at index {index}");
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
        _length = 0;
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
            Add(new TextWord(value));
        }
    }

    public event EventHandler<EventArgs>? Changed;

    /// <summary>
    /// Gets the sum of all word lengths in this list.
    /// </summary>
    public int Length => _length;
    /// <summary>
    /// Gets the number of words contained in this list.
    /// </summary>
    public int Count => _words.Count;
    public bool IsEmpty => _words.Count == 0;
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public IEnumerator<IWord> GetEnumerator() => _words.GetEnumerator();
}

internal class WordListPosition
{
    public LinkedListNode<IWord> Node { get; }
    public int Index { get; }
    public int Offset { get; }
    public WordListPosition(LinkedListNode<IWord> node, int index, int offset)
    {
        Node = node;
        Index = index;
        Offset = offset;
    }
    public override string ToString() => $"({Index},{Offset},\"{Node}\")";
}
