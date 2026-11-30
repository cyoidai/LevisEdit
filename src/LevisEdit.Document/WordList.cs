using System.Collections;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that stores and handles the manipulation of
/// words in a document. The underlying data structure is a linked list.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    public List<IWord> LastRemovedWords = new();
    private readonly LinkedList<IWord> _words = [];
    private int _length = 0;
    private readonly int _ownerThreadId;
    private readonly Stack<IEvent> _undoStack = new Stack<IEvent>();
    private readonly Stack<IEvent> _redoStack = new  Stack<IEvent>();

    public WordList()
    {
        _ownerThreadId = Environment.CurrentManagedThreadId;
    }

    /// <summary>
    /// Appends a word to the end of the structure.
    /// </summary>
    /// <param name="word">The word to add.</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Add(IWord word)
    {
        VerifyThread();
        LinkedListNode<IWord> last = _words.AddLast(word);
        Merge(Trim([last.Previous, last])!);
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
        VerifyThread();
        if (index == _length) return Add(word);

        WordPosition position = PositionOf(index);
        LinkedListNode<IWord>? left, center, right;
        if (position.Offset > 0)
        {
            left = position.Node;
            right = Split(left, position.Offset);
            center = _words.AddAfter(left, word);
        }
        else
        {
            right = position.Node;
            center = _words.AddBefore(right, word);
            left = center.Previous;
        }
        _length += word.Length;
        Merge(Trim([left, center, right])!);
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
        VerifyThread();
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
        VerifyThread();
        if (length == 0) return this;
        ArgumentOutOfRangeException.ThrowIfNegative(length);
        List<IWord> removedWords = new List<IWord>();
        WordPosition start = PositionOf(index);
        LinkedListNode<IWord>? node = Split(start.Node, start.Offset);
        LinkedListNode<IWord>? left = start.Node;
        LinkedListNode<IWord>? right = null;
        int lengthLeft = length;
        while (lengthLeft > 0 && node is not null)
        {
            if (lengthLeft < node.Value.Length)
            {
                right = Split(node, lengthLeft);
                removedWords.Add(node.Value);
                _words.Remove(node);
                break;
            }
            lengthLeft -= node.Value.Length;
            LinkedListNode<IWord> toRemove = node;
            node = node.Next;
            right = node;
            removedWords.Add(toRemove.Value);
            _words.Remove(toRemove);
        }
        Merge(Trim([left.Previous, left, right, right?.Next])!);
        _length -= length;
        Changed?.Invoke(this, EventArgs.Empty);
        LastRemovedWords = removedWords;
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
        VerifyThread();
        List<IWord> words = [];
        WordPosition start = PositionOf(index);
        LinkedListNode<IWord>? node = start.Node;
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
    private void Merge(List<LinkedListNode<IWord>?> nodes)
    {
        for (int i = nodes.Count - 2; i >= 0; --i)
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
    /// Removes nodes containing zero-width words.
    /// </summary>
    /// <param name="nodes">Nodes to trim</param>
    /// <returns>Copy of the input list with trimmed nodes removed.</returns>
    private List<LinkedListNode<IWord>> Trim(List<LinkedListNode<IWord>?> nodes)
    {
        List<LinkedListNode<IWord>> trimmed = [];
        foreach (LinkedListNode<IWord>? node in nodes)
        {
            if (node is null) continue;
            if (node.Value.Length == 0)
                _words.Remove(node);
            else
                trimmed.Add(node);
        }
        return trimmed;
    }

    /// <summary>
    /// Gets the word position of a given index.
    /// </summary>
    /// <param name="index"></param>
    /// <returns></returns>
    /// <exception cref="IndexOutOfRangeException">Index is invalid.</exception>
    /// <exception cref="InvalidOperationException">Structure is empty.</exception>
    private WordPosition PositionOf(int index)
    {
        if (IsEmpty) throw new InvalidOperationException($"Cannot get word at index {index}, the structure is empty");
        if (index < 0) throw new IndexOutOfRangeException("Index must be non-negative");

        int indicesLeft = index;
        int listIndex = 0;
        LinkedListNode<IWord>? node = _words.First!;
        while (node is not null)
        {
            // target index falls within this string
            if (indicesLeft < node.Value.Length)
                return new WordPosition(node, listIndex, indicesLeft);
            // skip past this string
            indicesLeft -= node.Value.Length;
            node = node.Next;
            listIndex++;
        }
        throw new IndexOutOfRangeException($"Cannot find a word at index {index}");
    }

    /// <summary>
    /// Removes the style from a selection of text, setting
    /// <see cref="IWord.Style"/> to null.
    /// </summary>
    /// <param name="index">Index to start clearing at</param>
    /// <param name="length">Length to clear</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList ClearStyle(int index, int length) => ApplyStyle(index, length, null);

    /// <summary>
    /// Sets the style of a selection of text.
    /// </summary>
    /// <param name="index">Index to start styling at</param>
    /// <param name="length">Length to style</param>
    /// <param name="style">The style to apply, or null to clear the style</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList ApplyStyle(int index, int length, IStyle? style)
    {
        VerifyThread();
        if (length == 0) return this;
        ArgumentOutOfRangeException.ThrowIfNegative(length);

        WordPosition start = PositionOf(index);
        LinkedListNode<IWord>? node = Split(start.Node, start.Offset);
        List<LinkedListNode<IWord>?> toMerge = [start.Node.Previous, start.Node];
        LinkedListNode<IWord>? right = null;
        int lengthLeft = length;
        while (lengthLeft > 0 && node is not null)
        {
            if (lengthLeft < node.Value.Length)
            {
                right = Split(node, lengthLeft);
                node.Value.Style = style;
                toMerge.Add(node);
                break;
            }
            node.Value.Style = style;
            toMerge.Add(node);
            lengthLeft -= node.Value.Length;
            node = node.Next;
            right = node;
        }
        toMerge.Add(right);
        toMerge.Add(right?.Next);
        Merge(Trim(toMerge)!);
        Changed?.Invoke(this, EventArgs.Empty);

        return this;
    }

    public List<TextSpan> Search(string searchString)
    {
        var instances = new List<TextSpan>();
        if (searchString.Length == 0) return new List<TextSpan>();
        var indexInString = 0;
        for (var i = 0; i < Length; i++)
        {
            if (Slice(i, 1)[0] is TextWord slice)
            {
                if(!slice.Equals(new TextWord(searchString[indexInString].ToString(), slice.Style))) continue;
            }
            else
            {
                continue;
            }
            var match = true;
            indexInString = 1;
            for (var j = 1; j < searchString.Length && j < Length; j++)
            {
                if (Slice(i + j, 1)[0] is TextWord slice2)
                {
                    if(!slice2.Equals(new TextWord(searchString[indexInString].ToString(), slice.Style))) continue;
                }
                else
                {
                    match = false;
                    break;
                }
                indexInString++;
            }
            if(!match) continue;
            instances.Add(new TextSpan(i, searchString.Length));
            i += searchString.Length;
            indexInString = 0;
        }
        return instances;
    }

    /// <summary>
    /// Removes all references to a given style from all words and sets
    /// <see cref="IWord.Style"/> to null.
    /// </summary>
    /// <param name="style">The style to remove</param>
    internal void RemoveStyle(IStyle style)
    {
        VerifyThread();
        foreach (IWord word in _words)
            if (word.Style is not null)
                if (word.Style.Id == style.Id)
                    word.Style = null;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Clear()
    {
        VerifyThread();
        _words.Clear();
        _undoStack.Clear();
        _redoStack.Clear();
        _length = 0;
        Changed?.Invoke(this, EventArgs.Empty);
    }

    public void Undo()
    {
        VerifyThread();
        if(_undoStack.Count == 0) return;
        IEvent lastEvent = _undoStack.Pop();
        lastEvent.Undo();
        _redoStack.Push(lastEvent);
    }

    public void Redo()
    {
        VerifyThread();
        if(_redoStack.Count == 0) return;
        IEvent lastEvent = _redoStack.Pop();
        lastEvent.Redo();
        _undoStack.Push(lastEvent);
    }

    public void RemoveEventFactory(int index)
    {
        _undoStack.Push(new RemoveEvent(LastRemovedWords.ToList(), index, this));
        LastRemovedWords.Clear();
        _redoStack.Clear();
    }

    public void InsertEventFactory(IWord word, int index)
    {
        _undoStack.Push(new InsertEvent(word, index, this));
        _redoStack.Clear();
    }

    public void ApplyEventFactory(int index, int length, IStyle? newStyle)
    {
        IEvent newEvent = new ApplyEvent(index, length, newStyle, this);
        _undoStack.Push(newEvent);
        _redoStack.Clear();
    }

    public void ReplaceEventFactory(int index, IWord word)
    {
        RemoveEvent remove = new RemoveEvent(LastRemovedWords.ToList(), index, this);
        LastRemovedWords.Clear();
        InsertEvent insert = new InsertEvent(word, index, this);
        _undoStack.Push(new ReplaceEvent(insert, remove));
        _redoStack.Clear();
    }

    private void VerifyThread()
    {
        if (Environment.CurrentManagedThreadId != _ownerThreadId)
            throw new InvalidOperationException(
                "This object can only be accessed from its initializing thread.");
    }

    /// <summary>
    /// This method is to be used by <see cref="LevisDocument"/> only. This is
    /// because style comparison is done via style ids, and it isn't until
    /// styles are registered with a document. do those ids become valid
    /// identifiers.
    /// </summary>
    internal bool IsStyleInUse(IStyle style)
    {
        foreach (IWord word in _words)
            if (word.Style is not null && word.Style.Id == style.Id)
                return true;
        return false;
    }

    /// <summary>
    /// Shorthand for getting and setting only textual data from the document.
    /// This should only be used for testing and debugging since it relies on
    /// <see cref="IWord.ToString"/> which does not reflect actual textual
    /// content of a word.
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
            VerifyThread();
            Clear();
            if (value.Length > 0)
                Add(new TextWord(value));
        }
    }

    /// <inheritdoc cref="Text"/>
    public override string ToString() => Text;

    public event EventHandler<EventArgs>? Changed;

    /// <summary>
    /// Gets the sum of all word lengths in this data structure.
    /// </summary>
    public int Length => _length;
    /// <summary>
    /// Gets the number of words contained in this data structure.
    /// </summary>
    public int Count => _words.Count;
    public bool IsEmpty => _words.Count == 0;
    IEnumerator IEnumerable.GetEnumerator() => GetEnumerator();
    public IEnumerator<IWord> GetEnumerator() => _words.GetEnumerator();
}

internal readonly struct WordPosition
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

public readonly struct TextSpan
{
    public int Index { get; }
    public int Offset { get; }
    public int EndIndex => Index + Offset;

    public TextSpan(int index, int offset)
    {
        Index = index;
        Offset = offset;
    }

    public override string ToString() => $"({Index}:{Offset})";
}

public interface IEvent
{
    public void Undo();
    public void Redo();
};

internal class RemoveEvent : IEvent
{
    private List<IWord> Words { get; }
    private int Index { get; }
    private WordList List { get; }

    internal RemoveEvent(List<IWord> words, int index, WordList list)
    {
        Words = words;
        Index = index;
        List = list;
    }

    public void Undo()
    {
        int index = Index;
        foreach (IWord word in Words)
        {
            List.Insert(index, word);
            index += word.Length;
        }
    }

    public void Redo()
    {
        int length = Words.Sum(word => word.Length);
        List.Remove(Index, length);
    }
}

internal class InsertEvent : IEvent
{
    private IWord Word { get; }
    private int Index { get; }
    private WordList List { get; }

    internal InsertEvent(IWord word, int index, WordList list)
    {
        Word = word;
        Index = index;
        List =  list;
    }

    public void Undo()
    {
        List.Remove(Index, Word.Length);
    }

    public void Redo()
    {
        List.Insert(Index, Word);
    }
}

internal class ApplyEvent : IEvent
{
    private int Index { get; }
    private int Length { get; }
    private IStyle? NewStyle { get; }
    private WordList List { get; }

    internal ApplyEvent(int index, int length, IStyle? newStyle, WordList list)
    {
        Index = index;
        Length = length;
        NewStyle = newStyle;
        List =  list;
    }

    public void Undo()
    {

    }

    public void Redo()
    {
        List.ApplyStyle(Index, Length, NewStyle);
    }
}

internal class ReplaceEvent : IEvent
{
    private InsertEvent Insert { get; }
    private RemoveEvent Remove { get; }

    internal ReplaceEvent(InsertEvent insert, RemoveEvent remove)
    {
        Insert = insert;
        Remove = remove;
    }

    public void Undo()
    {
        Insert.Undo();
        Remove.Undo();
    }

    public void Redo()
    {
        Remove.Redo();
        Insert.Redo();
    }
}
