using System.Collections;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that stores and handles the manipulation of
/// words in a document. The underlying data structure is a linked list.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    private readonly LinkedList<IWord> _words = [];
    private int _length = 0;

    public WordList()
    {}

    /// <summary>
    /// Appends a word to the end of the structure.
    /// </summary>
    /// <param name="word">The word to add.</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Add(IWord word)
    {
        if (word.Length == 0) throw new ArgumentException("Word must have a non-zero length");
        LinkedListNode<IWord> last = _words.AddLast(word);
        Merge(last.Previous, last);
        _length += word.Length;
        Changed?.Invoke(this, EventArgs.Empty);
        return this;
    }

    /// <summary>
    /// Insets a word at a given index position.
    /// </summary>
    /// <param name="index">Index to insert the word at</param>
    /// <param name="word">The word to insert</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Insert(int index, IWord word)
    {
        if (index == Length)
            return Add(word);
        if (word.Length == 0) throw new ArgumentException("Word must have a non-zero length");
        WordPosition position = PositionOf(index);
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

    /// <summary>
    /// Removes a slice of text and replaces it with a new word to insert.
    /// </summary>
    /// <param name="index">Index to start removal at</param>
    /// <param name="length">Length to remove</param>
    /// <param name="word">The word to insert after deletion</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Replace(int index, int length, IWord word)
    {
        Remove(index, length);
        Insert(index, word);
        return this;
    }

    /// <summary>
    /// Removes a single character at a given index position.
    /// </summary>
    /// <param name="index">The index of the character to remove</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Remove(int index) => Remove(index, 1);

    /// <summary>
    /// Removes a selection of text.
    /// </summary>
    /// <param name="index">Index to start removal at</param>
    /// <param name="length">Length to remove</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Remove(int index, int length)
    {
        if (length <= 0) return this;
        WordPosition start = PositionOf(index);
        if (start.Node.Value.Length == 0)
        {
            _words.Remove(start.Node.Value);
            return this;
        }
        LinkedListNode<IWord>? node = Split(start.Node, start.Offset);
        LinkedListNode<IWord>? left = start.Node;
        LinkedListNode<IWord>? right = null;
        int lengthLeft = length;
        while (lengthLeft > 0 && node is not null)
        {
            if (lengthLeft < node.Value.Length)
            {
                right = Split(node, lengthLeft);
                _words.Remove(node);
                break;
            }
            lengthLeft -= node.Value.Length;
            LinkedListNode<IWord> toRemove = node;
            node = node.Next;
            right = node;
            _words.Remove(toRemove);
        }
        Merge(left, right);
        _length -= length;
        Changed?.Invoke(this, EventArgs.Empty);
        return this;
    }

    /// <summary>
    /// Returns a slice of the overall data structure.
    /// </summary>
    /// <param name="index">Index to start the slice at</param>
    /// <param name="length">Length of the slice</param>
    /// <returns>List of words containing the sliced data.</returns>
    public List<IWord> Slice(int index, int length)
    {
        List<IWord> words = [];
        WordPosition start = PositionOf(index);
        LinkedListNode<IWord>? node = At(start.Index);
        if (start.Offset + length > node.Value.Length)
        {
            words.Add(node.Value[start.Offset..]);
            int lengthLeft = length - (node.Value.Length - start.Offset);
            node = node.Next;
            while (lengthLeft > 0 && node is not null)
            {
                if (lengthLeft < node.Value.Length)
                {
                    words.Add(node.Value[..lengthLeft]);
                    break;
                }
                words.Add(node.Value);
                lengthLeft -= node.Value.Length;
                node = node.Next;
            }
        }
        else if (length == 0)
            return words;
        else
            words.Add(node.Value[start.Offset..(start.Offset + length)]);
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
        throw new IndexOutOfRangeException($"Index {index} is not a valid index");
    }

    /// <summary>
    /// Splits a node into two nodes at a given index value.
    /// </summary>
    /// <param name="node">Node to split</param>
    /// <param name="index">Index value to split at</param>
    /// <returns>The newly-created node right of the input node.</returns>
    private LinkedListNode<IWord> Split(LinkedListNode<IWord> node, int index)
    {
        IWord left = node.Value[..index];
        IWord right = node.Value[index..];
        node.Value = left;
        return _words.AddAfter(node, right);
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
            if (leftTextWord.Style == rightTextWord.Style)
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
    private WordPosition PositionOf(int index)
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
            return new WordPosition(previousNode, listIndex, listOffset);
        throw new IndexOutOfRangeException($"Cannot find a word at index {index}");
    }

    public void ApplyStyle(int index, int length, IStyle? style = null)
    {
        throw new NotImplementedException();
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
            if (value.Length > 0)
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

internal class WordPosition
{
    public LinkedListNode<IWord> Node { get; }
    public int Index { get; }
    public int Offset { get; }
    public WordPosition(LinkedListNode<IWord> node, int index, int offset)
    {
        Node = node;
        Index = index;
        Offset = offset;
    }
    public override string ToString() => $"({Index},{Offset},\"{Node}\")";
}
