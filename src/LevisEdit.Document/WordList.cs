using System.Collections;
using System.Diagnostics;
using System.Text;

namespace LevisEdit.Document;

/// <summary>
/// This class is the data structure that stores and handles the manipulation of
/// words in a document. The underlying data structure is a linked list.
/// </summary>
public class WordList : IEnumerable<IWord>
{
    private List<IWord> _lastRemovedWords = [];
    private readonly LinkedList<IWord> _words = [];
    private int _length;
    private readonly int _ownerThreadId = Environment.CurrentManagedThreadId;
    private readonly LinkedList<IWordListEvent> _undoStack = new();
    private readonly LinkedList<IWordListEvent> _redoStack = new();
    private static readonly TimeSpan MaxCoalesceGap = TimeSpan.FromMilliseconds(2000);
    private const int MaxCharacterCount = 100;
    private const int MaxStackCount = 100;

    /// <summary>
    /// Appends a word to the end of the structure.
    /// </summary>
    /// <param name="word">The word to add.</param>
    /// <param name="undoEvent">Whether the Event should be added to the undo stack.</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Add(IWord word, bool undoEvent = false)
    {
        IWord wordCopy = word.Copy();
        VerifyThread();
        LinkedListNode<IWord> last = _words.AddLast(word);
        Merge(Trim([last.Previous, last])!);
        _length += word.Length;
        Changed?.Invoke(this, EventArgs.Empty);
        AddEventFactory(wordCopy, undoEvent);
        return this;
    }

    /// <summary>
    /// Insets a word at a given index position.
    /// </summary>
    /// <param name="index">Index to insert the word at</param>
    /// <param name="word">The word to insert</param>
    /// <param name="undoEvent">Whether the Event is added to the undo stack</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Insert(int index, IWord word, bool undoEvent = false)
    {
        IWord wordCopy = word.Copy();
        VerifyThread();
        if (index == _length) return Add(word, undoEvent);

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
        InsertEventFactory(wordCopy, index, undoEvent);
        return this;
    }

    /// <summary>
    /// Removes a slice of text and replaces it with a new word to insert.
    /// </summary>
    /// <param name="index">Index to start removal at</param>
    /// <param name="length">Length to remove</param>
    /// <param name="word">The word to insert after deletion</param>
    /// <param name="undoEvent">Whether the event is added to the undo stack</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Replace(int index, int length, IWord word, bool undoEvent = false)
    {
        VerifyThread();
        Remove(index, length, false, true);
        Insert(index, word.Copy());
        ReplaceEventFactory(index, word, undoEvent);
        return this;
    }

    /// <summary>
    /// Removes a single character at a given index position.
    /// </summary>
    /// <param name="index">The index of the character to remove</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Remove(int index) => Remove(index, 1, true);

    /// <summary>
    /// Removes a selection of text.
    /// </summary>
    /// <param name="index">Index to start removal at</param>
    /// <param name="length">Length to remove</param>
    /// <param name="undoEvent">Whether an Event should be added to the undo stack</param>
    /// <param name="replaceEvent">Whether this is being called as a replace event</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList Remove(int index, int length, bool undoEvent = false, bool replaceEvent = false)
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
        _lastRemovedWords = removedWords;
        if(!replaceEvent)RemoveEventFactory(index, undoEvent);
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
    /// <param name="undoEvent">Whether the Event should be added to the undo stack</param>
    /// <returns>This instance, to allow for methods to be chained.</returns>
    public WordList ApplyStyle(int index, int length, IStyle? style, bool undoEvent = false)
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

    public List<TextSpan> Search(string searchString, bool matchCase)
    {
        var instances = new List<TextSpan>();
        if(string.IsNullOrEmpty(searchString) || Length <  searchString.Length) return instances;
        var spanLength = searchString.Length;
        var maxStart = Length - spanLength;
        for (var i = 0; i < maxStart; i++)
        {
            var candidateSlice = Slice(i, spanLength);
            var match = true;
            var matchedChars = 0;
            foreach (var word in candidateSlice)
            {
                if (word is not TextWord textWord)
                {
                    match = false;
                    break;
                }
                for(var j = 0; j < textWord.Text.Length && matchedChars < spanLength; j++)
                {
                    if (!CheckMatch(textWord.Text[j], searchString[matchedChars], matchCase))
                    {
                        match = false;
                        break;
                    }
                    matchedChars++;
                }
                if(!match) break;
            }
            if(!match || matchedChars < spanLength) continue;
            instances.Add(new TextSpan(i, spanLength));
            i += spanLength - 1;
        }
        return instances;
    }

    private bool CheckMatch(char char1, char char2, bool matchCase)
    {
        if (matchCase)
        {
            return char1 == char2;
        }
        return char.ToUpper(char1) == char.ToUpper(char2);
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
    
    #region UNDO_REDO_METHODS
    public (IWordListEvent?, int) Undo()
    {
        VerifyThread();
        if(_undoStack.Count == 0) return (null, 0);
        IWordListEvent lastWordListEvent = _undoStack.First();
        lastWordListEvent.Undo();
        _undoStack.RemoveFirst();
        _redoStack.AddFirst(lastWordListEvent);
        return (lastWordListEvent, _undoStack.Count);
    }

    public IWordListEvent? Redo()
    {
        VerifyThread();
        if(_redoStack.Count == 0) return null;
        IWordListEvent lastWordListEvent = _redoStack.First();
        lastWordListEvent.Redo();
        _redoStack.RemoveFirst();
        _undoStack.AddFirst(lastWordListEvent);
        TrimUndoStack();
        return lastWordListEvent;
    }

    private void TrimUndoStack()
    {
        while(_undoStack.Count > MaxStackCount) _undoStack.RemoveLast();
    }
    #endregion UNDO_REDO_METHODS
    
    #region EVENT_FACTORIES
    private void RemoveEventFactory(int index, bool undoEvent)
    {
        long now = Stopwatch.GetTimestamp();
        RemoveWordListEvent remove = new RemoveWordListEvent([.. _lastRemovedWords], index, now,this);
        if (undoEvent)
        {
            var lastWordListEvent = _undoStack.First?.Value;
            if (lastWordListEvent is RemoveWordListEvent previousRemove &&
                Stopwatch.GetElapsedTime(previousRemove.Timestamp, now) <= MaxCoalesceGap &&
                previousRemove.Length + remove.Length <= MaxCharacterCount && 
                IsAdjacentRemove(previousRemove, index, remove.Length))
            {
                int mergedIndex = Math.Min(index, previousRemove.Index);
                var mergedWords = index < previousRemove.Index
                    ? MergeWords(remove.Words, previousRemove.Words)
                    : MergeWords(previousRemove.Words, remove.Words);
                remove = new RemoveWordListEvent(mergedWords, mergedIndex, now, this);
                _undoStack.RemoveFirst();
            }
            _undoStack.AddFirst(remove);
            TrimUndoStack();
            _redoStack.Clear();
        }
        _lastRemovedWords.Clear();
    }

    private static bool IsAdjacentRemove(RemoveWordListEvent prev, int nextIndex, int nextLength)
    {
        if (nextIndex + nextLength == prev.Index) return true;
        return nextIndex == prev.Index || nextIndex == prev.Index + prev.Length;
    }

    private List<IWord> MergeWords(List<IWord> first, List<IWord> second)
    {
        if (first.Count == 0) return second;
        if (second.Count == 0) return first;
        var result = new List<IWord>(first.Count +  second.Count);
        result.AddRange(first);
        result.AddRange(second);
        return result;
    }

    private void InsertEventFactory(IWord word, int index, bool undoEvent)
    {
        long now = Stopwatch.GetTimestamp();
        IWordListEvent insert = new InsertWordListEvent(word, index, now, this);
        if (!undoEvent) return;
        var lastWordListEvent = _undoStack.First?.Value;
        if (lastWordListEvent is InsertWordListEvent insertWordListEvent &&
            Stopwatch.GetElapsedTime(insertWordListEvent.Timestamp, now) <= MaxCoalesceGap &&
            insertWordListEvent.Index + insertWordListEvent.Length == index && 
            word is TextWord textWord && insertWordListEvent.Word is TextWord oldWord && 
            ReferenceEquals(oldWord.Style, textWord.Style) && oldWord.Length + textWord.Length <= MaxCharacterCount)
        {
            TextWord newWord = new TextWord(oldWord.Text + textWord.Text, oldWord.Style);
            insert = new InsertWordListEvent(newWord, insertWordListEvent.Index, now, this);
            _undoStack.RemoveFirst();
        }
        _undoStack.AddFirst(insert);
        TrimUndoStack();
        _redoStack.Clear();
    }

    private void ApplyEventFactory(int index, int length, IStyle? newStyle, bool undoEvent)
    {
        long now = Stopwatch.GetTimestamp();
        IWordListEvent apply = new ApplyWordListEvent(index, length, newStyle, now, this);
        if (!undoEvent) return;
        _undoStack.AddFirst(apply);
        TrimUndoStack();
        _redoStack.Clear();
    }

    private void ReplaceEventFactory(int index, IWord word, bool undoEvent)
    {
        long now = Stopwatch.GetTimestamp();
        RemoveWordListEvent removeWordList = new RemoveWordListEvent([.. _lastRemovedWords], index, now,this);
        _lastRemovedWords.Clear();
        InsertWordListEvent insertWordList = new InsertWordListEvent(word, index, now, this);
        IWordListEvent replace = new ReplaceWordListEvent(insertWordList, removeWordList, now);
        if (!undoEvent) return;
        _undoStack.AddFirst(replace);
        TrimUndoStack();
        _redoStack.Clear();
    }

    private void AddEventFactory(IWord word, bool undoEvent)
    {
        long now = Stopwatch.GetTimestamp();
        AddWordListEvent add = new AddWordListEvent(word, now, this);
        if (!undoEvent) return;
        var lastWordListEvent = _undoStack.First?.Value;
        if (lastWordListEvent is AddWordListEvent previousAdd &&
            Stopwatch.GetElapsedTime(previousAdd.Timestamp, now) <= MaxCoalesceGap &&
            previousAdd.Index + previousAdd.Length == add.Index &&
            word is TextWord textWord && previousAdd.Word is TextWord oldWord &&
            ReferenceEquals(oldWord.Style, textWord.Style) && oldWord.Length + textWord.Length <= MaxCharacterCount)
        {
            TextWord newWord = new TextWord(oldWord.Text + textWord.Text, oldWord.Style);
            add = new AddWordListEvent(newWord, now, this);
            _undoStack.RemoveFirst();
        }
        _undoStack.AddFirst(add);
        TrimUndoStack();
        _redoStack.Clear();
    }
    
    public WordList ReplaceAll(int count)
    {
        long now = Stopwatch.GetTimestamp();
        if (count <= 0) return this;
        if (_undoStack.Count < count)
            throw new InvalidOperationException("Not enough events on the undo stack to group.");
        List<IWordListEvent> replaceEvents = new List<IWordListEvent>(count);
        for (var i = 0; i < count; i++)
        {
            replaceEvents.Add(_undoStack.First());
            _undoStack.RemoveFirst();
        }
        replaceEvents.Reverse();
        CompositeEvent compositeEvent = new CompositeEvent(replaceEvents, now);
        _undoStack.AddFirst(compositeEvent);
        TrimUndoStack();
        _redoStack.Clear();
        return this;
    }
    #endregion EVENT_FACTORIES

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

#region INTERNAL_STRUCTS
internal readonly struct WordPosition(LinkedListNode<IWord> node, int index, int offset)
{
    public LinkedListNode<IWord> Node { get; } = node;
    public int Index { get; } = index;
    public int Offset { get; } = offset;

    public override string ToString() => $"({Index},{Offset},\"{Node}\")";
}

public readonly struct TextSpan(int index, int offset)
{
    public int Index { get; } = index;
    public int Offset { get; } = offset;
    public int EndIndex => Index + Offset;

    public override string ToString() => $"({Index}:{Offset})";
}
#endregion INTERNAL_STRUCTS

#region WORDLIST_EVENTS
public enum EditAction
{
    Undo,
    Redo
}

public interface IWordListEvent
{
    internal void Undo();
    internal void Redo();
    int Index { get; }
    long Timestamp { get; }
    int GetCaretOffset(EditAction action);

};

public class RemoveWordListEvent : IWordListEvent
{
    private List<IWord> _Words { get; }
    private int _index { get; }
    private WordList List { get; }
    private long CreationTime { get; }

    internal RemoveWordListEvent(List<IWord> words, int index, long creationTime, WordList list)
    {
        _Words = words;
        _index = index;
        List = list;
        CreationTime = creationTime;
    }

    public int Index => _index;
    public int Length => _Words.Sum(word => word.Length);
    public List<IWord> Words => _Words;
    public long Timestamp => CreationTime;

    public int GetCaretOffset(EditAction action) =>
        action == EditAction.Undo ? Length : 0;

    public void Undo()
    {
        int index = _index;
        foreach (IWord word in _Words)
        {
            List.Insert(index, word.Copy());
            index += word.Length;
        }
    }

    public void Redo()
    {
        List.Remove(_index, Length);
    }
}

public class InsertWordListEvent : IWordListEvent
{
    private IWord _Word { get; }
    private int _index { get; }
    private WordList List { get; }
    private long CreationTime { get; }

    internal InsertWordListEvent(IWord word, int index, long creationTime, WordList list)
    {
        _Word = word;
        _index = index;
        List =  list;
        CreationTime = creationTime;
    }

    public int Index => _index;
    public int Length => _Word.Length;
    public IWord Word => _Word;
    public long Timestamp => CreationTime;
    
    public int GetCaretOffset(EditAction action) =>
        action == EditAction.Redo ? Length : 0;

    public void Undo()
    {
        List.Remove(_index, _Word.Length);
    }

    public void Redo()
    {
        List.Insert(_index, _Word.Copy());
    }
}

public class ApplyWordListEvent : IWordListEvent
{
    private int _index { get; }
    private int Length { get; }
    private IStyle? NewStyle { get; }
    private WordList List { get; }
    private long CreationTime { get; }

    internal ApplyWordListEvent(int index, int length, IStyle? newStyle, long creationTime, WordList list)
    {
        _index = index;
        Length = length;
        NewStyle = newStyle;
        List =  list;
        CreationTime = creationTime;
    }
    
    public int Index => _index;
    public long  Timestamp => CreationTime;
    public int GetCaretOffset(EditAction action) => _index + Length;

    public void Undo()
    {

    }

    public void Redo()
    {
        List.ApplyStyle(_index, Length, NewStyle);
    }
}

public class ReplaceWordListEvent : IWordListEvent
{
    private RemoveWordListEvent RemoveWordListEvent { get; }
    private InsertWordListEvent InsertWordListEvent { get; }
    private long CreationTime { get; }

    internal ReplaceWordListEvent(InsertWordListEvent insertWordListEvent, RemoveWordListEvent removeWordListEvent, 
        long creationTime)
    {
        RemoveWordListEvent = removeWordListEvent;
        InsertWordListEvent = insertWordListEvent;
        CreationTime = creationTime;
    }
    
    public int Index  => InsertWordListEvent.Index;
    public long  Timestamp => CreationTime;
    public int GetCaretOffset(EditAction action) =>
        action == EditAction.Redo
            ? InsertWordListEvent.Length
            : RemoveWordListEvent.Length;

    public void Undo()
    {
        InsertWordListEvent.Undo();
        RemoveWordListEvent.Undo();
    }

    public void Redo()
    {
        RemoveWordListEvent.Redo();
        InsertWordListEvent.Redo();
    }
}

public class AddWordListEvent : IWordListEvent
{
    private IWord _Word { get; }
    private int _length { get; }
    private WordList List { get; }
    private long CreationTime { get; }
    private int _index { get; }

    internal AddWordListEvent(IWord word, long creationTime, WordList list)
    {
        _Word = word;
        _length = _Word.Length;
        List = list;
        CreationTime = creationTime;
        _index = list.Length - _length;
    }

    public int Index => _index;
    public int Length => _length;
    public IWord Word => _Word;
    public long Timestamp => CreationTime;
    public int GetCaretOffset(EditAction action) => 
        action ==  EditAction.Redo ? Length : 1;


    public void Undo()
    {
        List.Remove(_index, _length);
    }

    public void Redo()
    {
        List.Add(_Word);
    }
}

public class CompositeEvent : IWordListEvent
{
    private IReadOnlyList<IWordListEvent> EventList { get; }
    private long CreationTime { get; }

    internal CompositeEvent(IReadOnlyList<IWordListEvent> eventList, long  creationTime)
    {
        if (eventList is null || eventList.Count == 0) 
            throw new ArgumentException("Composite Event requires at least one event", nameof(eventList));  
        EventList = eventList;
        CreationTime = creationTime;
    }
    
    public int Index => EventList[^1].Index;
    public long Timestamp => CreationTime;

    public int GetCaretOffset(EditAction action) => EventList[^1].GetCaretOffset(action);

    public void Undo()
    {
        for(var i = EventList.Count - 1; i >= 0; i--) EventList[i].Undo();
    }

    public void Redo()
    {
        foreach (IWordListEvent e in EventList) e.Redo();
    }
}
#endregion WORDLIST_EVENTS
