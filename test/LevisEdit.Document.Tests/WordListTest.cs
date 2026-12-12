
namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class WordListTest
{
    [Test]
    public static void CreateEmptyStructure()
    {
        WordList words = new();
        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Length, Is.EqualTo(0));
        Assert.That(words.Count, Is.EqualTo(0));
    }

    [Test]
    public static void SetAndGetText()
    {
        WordList words = new(){ Text = "hello world" };
        Assert.That(words.Text, Is.EqualTo("hello world"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Clear()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello"))
            .Add(new TextWord(" "))
            .Add(new TextWord("world"));
        words.Clear();
        Assert.That(words.Text, Is.Empty);
        Assert.That(words, Is.Empty);
        Assert.That(words, Has.Count.EqualTo(0));
    }

    [Test]
    public static void AppendText()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello"))
            .Add(new TextWord(" "))
            .Add(new TextWord("world"));
        Assert.That(words.Text, Is.EqualTo("hello world"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void InsertTextStart()
    {
        WordList words = new();
        words.Text = "ello world";
        words.Insert(0, new TextWord("h"));
        Assert.That(words.Text, Is.EqualTo("hello world"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void InsertTextMiddle()
    {
        WordList words = new();
        words.Text = "hello world";
        words.Insert(5, new TextWord(","));
        Assert.That(words.Text, Is.EqualTo("hello, world"));
        Assert.That(words.Length, Is.EqualTo(12));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void InsertTextEnd()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Insert(11, new TextWord("!"));
        Assert.That(words.Text, Is.EqualTo("hello world!"));
        Assert.That(words.Length, Is.EqualTo(12));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Insert1()
    {
        WordList words = new WordList()
            .Insert(0, new TextWord("hi"));
        Assert.That(words.Text, Is.EqualTo("hi"));
        Assert.That(words.Length, Is.EqualTo(2));
        Assert.That(words.Count, Is.EqualTo(1));
    }

    [Test]
    public static void RemoveTextNothing()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Remove(1, 0);
        Assert.That(words.Text, Is.EqualTo("hello world"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void RemoveTextFromMiddle()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Remove(5);
        Assert.That(words.Text, Is.EqualTo("helloworld"));
        Assert.That(words.Length, Is.EqualTo(10));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void RemoveTextFromBeginning()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Remove(0, 6);
        Assert.That(words.Text, Is.EqualTo("world"));
        Assert.That(words.Length, Is.EqualTo(5));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void RemoveTextFromEnd()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Remove(5, 6);
        Assert.That(words.Text, Is.EqualTo("hello"));
        Assert.That(words.Length, Is.EqualTo(5));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Remove1()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello", new TextStyle()))
            .Add(new TextWord("world", new TextStyle()))
            .Remove(5, 5);
        Assert.That(words.Text, Is.EqualTo("hello"));
        Assert.That(words.Length, Is.EqualTo(5));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Remove2()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello", new TextStyle()))
            .Add(new TextWord(" ", new TextStyle()))
            .Add(new TextWord("world", new TextStyle()))
            .Remove(5, 2);
        Assert.That(words.Text, Is.EqualTo("helloorld"));
        Assert.That(words.Length, Is.EqualTo(9));
        Assert.That(words, Has.Count.EqualTo(2));
    }

    [Test]
    public static void Remove3()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello", new TextStyle()))
            .Add(new TextWord(" ", new TextStyle()))
            .Add(new TextWord("wor", new TextStyle()))
            .Add(new TextWord("ld", new TextStyle()))
            .Remove(5)
            .Remove(5)
            .Remove(5)
            .Remove(5)
            .Remove(5)
            .Remove(5);
        Assert.That(words.Text, Is.EqualTo("hello"));
        Assert.That(words.Length, Is.EqualTo(5));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Remove4()
    {
        WordList words = new WordList()
            .Add(new TextWord("a", new TextStyle()))
            .Add(new TextWord("b", new TextStyle()))
            .Add(new TextWord("c", new TextStyle()))
            .Remove(2)
            .Remove(1)
            .Remove(0);
        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Length, Is.EqualTo(0));
        Assert.That(words, Has.Count.EqualTo(0));
    }

    [Test]
    public static void Remove5()
    {
        WordList words = new WordList()
            .Add(new TextWord("a", new TextStyle()))
            .Add(new TextWord("b", new TextStyle()))
            .Add(new TextWord("c", new TextStyle()))
            .Remove(0)
            .Remove(0)
            .Remove(0);
        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Length, Is.EqualTo(0));
        Assert.That(words, Has.Count.EqualTo(0));
    }

    [Test]
    public static void Remove7()
    {
        TextStyle myStyle1 = new();
        TextStyle myStyle2 = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem", myStyle1))
            .Add(new TextWord("ipsum", myStyle2))
            .Add(new TextWord("dolor", myStyle1))
            .Remove(5, 5);
        Assert.That(words.Text, Is.EqualTo("loremdolor"));
        Assert.That(words.Length, Is.EqualTo(10));
        Assert.That(words.Count, Is.EqualTo(1));
    }


    [Test]
    public static void Replace()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Replace(6, 5, new TextWord("there"));
        Assert.That(words.Text, Is.EqualTo("hello there"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Replace1()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Replace(0, 5, new TextWord("bye"));
        Assert.That(words.Text, Is.EqualTo("bye world"));
        Assert.That(words.Length, Is.EqualTo(9));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Replace2()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"))
            .Replace(5, 1, new TextWord(", "));
        Assert.That(words.Text, Is.EqualTo("hello, world"));
        Assert.That(words.Length, Is.EqualTo(12));
        Assert.That(words, Has.Count.EqualTo(1));
    }

    [Test]
    public static void Replace3()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello", new TextStyle()))
            .Add(new TextWord("world", new TextStyle()))
            .Replace(4, 2, new TextWord("o, w"));
        Assert.That(words.Text, Is.EqualTo("hello, world"));
        Assert.That(words.Length, Is.EqualTo(12));
        Assert.That(words, Has.Count.EqualTo(3));
    }

    [Test]
    public static void Replace4()
    {
        TextStyle myStyle = new TextStyle();
        WordList words = new WordList()
            .Add(new TextWord("lorem", myStyle))
            .Add(new TextWord("ipsum", new TextStyle()))
            .Add(new TextWord("dolor", myStyle))
            .Replace(5, 5, new TextWord("ipsum", myStyle));

        Assert.That(words.Text, Is.EqualTo("loremipsumdolor"));
        Assert.That(words.Length, Is.EqualTo(15));
        Assert.That(words.Count, Is.EqualTo(1));
    }

    [Test]
    public static void Slice()
    {
        WordList words = new(){ Text = "hello world" };
        List<IWord> slice = words.Slice(3, 0);
        Assert.That(slice, Is.Empty);
    }

    [Test]
    public static void Slice1()
    {
        WordList words = new(){ Text = "hello world" };
        List<IWord> slice = words.Slice(6, 5);

        Assert.That(slice, Has.Count.EqualTo(1));
        Assert.That(slice.First(), Is.TypeOf<TextWord>());
        Assert.That(((TextWord)slice.First()).Text, Is.EqualTo("world"));
    }

    [Test]
    public static void Slice2()
    {
        WordList words = new() { Text = "hello world" };
        List<IWord> slice = words.Slice(0, 5);

        Assert.That(slice, Has.Count.EqualTo(1));
        Assert.That(slice.First(), Is.TypeOf<TextWord>());
        Assert.That(((TextWord)slice.First()).Text, Is.EqualTo("hello"));
    }

    [Test]
    public static void Slice3()
    {
        WordList words = new() { Text = "hello world" };
        List<IWord> slice = words.Slice(4, 3);

        Assert.That(slice, Has.Count.EqualTo(1));
        Assert.That(slice.First(), Is.TypeOf<TextWord>());
        Assert.That(((TextWord)slice.First()).Text, Is.EqualTo("o w"));
    }

    [Test]
    public static void Slice4()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello", new TextStyle()))
            .Add(new TextWord("world", new TextStyle()));
        List<IWord> slice = words.Slice(3, 4);

        Assert.That(slice, Has.Count.EqualTo(2));
        Assert.That(((TextWord)slice[0]).Text, Is.EqualTo("lo"));
        Assert.That(((TextWord)slice[1]).Text, Is.EqualTo("wo"));
    }

    [Test]
    public static void Slice5()
    {
        WordList words = new WordList()
            .Add(new TextWord("lorem ", new TextStyle()))
            .Add(new TextWord("ipsum ", new TextStyle()))
            .Add(new TextWord("dolor", new TextStyle()));
        List<IWord> slice = words.Slice(3, 11);

        Assert.That(slice, Has.Count.EqualTo(3));
        Assert.That(((TextWord)slice[0]).Text, Is.EqualTo("em "));
        Assert.That(((TextWord)slice[1]).Text, Is.EqualTo("ipsum "));
        Assert.That(((TextWord)slice[2]).Text, Is.EqualTo("do"));
    }

    [Test]
    public static void Trim()
    {
        WordList words = new WordList()
            .Add(new TextWord(""))
            .Add(new TextWord(""))
            .Add(new TextWord(""));
        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Length, Is.Zero);
        Assert.That(words.Count, Is.Zero);
    }

    [Test]
    public static void Trim1()
    {
        WordList words = new WordList()
            .Add(new TextWord("", new TextStyle()))
            .Add(new TextWord("", new TextStyle()))
            .Add(new TextWord("", new TextStyle()));
        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Length, Is.Zero);
        Assert.That(words.Count, Is.Zero);
    }

    [Test]
    public static void ApplyStyle()
    {
        TextStyle myStyle1 = new();
        TextStyle myStyle2 = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem ipsum"))
            .ApplyStyle(0, 6, myStyle1, false)
            .ApplyStyle(6, 5, myStyle2, false);
        IWord[] wordList = words.ToArray();

        Assert.That(words.Text, Is.EqualTo("lorem ipsum"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words.Count, Is.EqualTo(2));
        Assert.That(((TextWord)wordList[0]).Text, Is.EqualTo("lorem "));
        Assert.That(wordList[0].Style, Is.EqualTo(myStyle1));
        Assert.That(((TextWord)wordList[1]).Text, Is.EqualTo("ipsum"));
        Assert.That(wordList[1].Style, Is.EqualTo(myStyle2));
    }

    [Test]
    public static void ApplyStyle1()
    {
        TextStyle myStyle = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem ipsum"))
            .ApplyStyle(0, 6, myStyle, false)
            .ApplyStyle(6, 5, myStyle, false);
        IWord[] wordList = words.ToArray();

        Assert.That(words.Text, Is.EqualTo("lorem ipsum"));
        Assert.That(words.Length, Is.EqualTo(11));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(wordList[0].Style, Is.EqualTo(myStyle));
    }

    [Test]
    public static void ApplyStyleMidWord()
    {
        TextStyle myStyle = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem ipsum dolor"))
            .ApplyStyle(6, 5, myStyle, false);
        IWord[] wordList = words.ToArray();

        Assert.That(words.Text, Is.EqualTo("lorem ipsum dolor"));
        Assert.That(words.Length, Is.EqualTo(17));
        Assert.That(words.Count, Is.EqualTo(3));
        Assert.That(((TextWord)wordList[0]).Text, Is.EqualTo("lorem "));
        Assert.That(wordList[0].Style, Is.Null);
        Assert.That(((TextWord)wordList[1]).Text, Is.EqualTo("ipsum"));
        Assert.That(wordList[1].Style, Is.EqualTo(myStyle));
        Assert.That(((TextWord)wordList[2]).Text, Is.EqualTo(" dolor"));
        Assert.That(wordList[2].Style, Is.Null);
    }

    [Test]
    public static void ClearStyle()
    {
        TextStyle myStyle1 = new();
        TextStyle myStyle2 = new();
        TextStyle myStyle3 = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem ", myStyle1))
            .Add(new TextWord("ipsum ", myStyle2))
            .Add(new TextWord("dolor", myStyle3))
            .ClearStyle(0, 17);
        IWord[] wordList = words.ToArray();

        Assert.That(words.Text, Is.EqualTo("lorem ipsum dolor"));
        Assert.That(words.Length, Is.EqualTo(17));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(wordList[0].Style, Is.Null);
    }

    [Test]
    public static void ClearStyle1()
    {
        TextStyle myStyle1 = new();
        TextStyle myStyle2 = new();
        TextStyle myStyle3 = new();
        WordList words = new WordList()
            .Add(new TextWord("lorem ", myStyle1))
            .Add(new TextWord("ipsum ", myStyle2))
            .Add(new TextWord("dolor", myStyle3))
            .ClearStyle(0, 17);
        IWord[] wordList = words.ToArray();

        Assert.That(words.Text, Is.EqualTo("lorem ipsum dolor"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(wordList[0].Style, Is.Null);
    }

    [Test]
    public static void Undo_Add()
    {
        TextStyle style1 = new(), style2 = new();
        WordList words = new WordList()
            .Add(new TextWord("hello", style1), true)
            .Add(new TextWord("world", style2), true);

        words.Undo();

        Assert.That(words.Text, Is.EqualTo("hello"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(5));

        words.Undo();

        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Count, Is.EqualTo(0));
        Assert.That(words.Length, Is.EqualTo(0));
    }

    [Test]
    public static void Undo_Insert()
    {
        WordList words = new WordList()
            .Insert(0, new TextWord("lorem dolor"), true)
            .Insert(6, new TextWord("ipsum "), true);

        words.Undo();

        Assert.That(words.Text, Is.EqualTo("lorem dolor"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(11));

        words.Undo();

        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Count, Is.EqualTo(0));
        Assert.That(words.Length, Is.EqualTo(0));
    }

    [Test]
    public static void Undo_Remove()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"), true)
            .Remove(0, 6, true)  // "world"
            .Remove(3, 2, true); // "wor"

        words.Undo();

        Assert.That(words.Text, Is.EqualTo("world"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(5));

        words.Undo();

        Assert.That(words.Text, Is.EqualTo("hello world"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(11));
    }

    [Test]
    public static void Redo_Add()
    {
        TextStyle style1 = new(), style2 = new();
        WordList words = new WordList()
            .Add(new TextWord("hello", style1), true)
            .Add(new TextWord("world", style2), true);

        words.Undo();
        words.Undo();

        words.Redo();

        Assert.That(words.Text, Is.EqualTo("hello"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(5));

        words.Redo();

        Assert.That(words.Text, Is.EqualTo("helloworld"));
        Assert.That(words.Count, Is.EqualTo(2));
        Assert.That(words.Length, Is.EqualTo(10));
    }

    [Test]
    public static void Redo_Insert()
    {
        WordList words = new WordList()
            .Insert(0, new TextWord("world"), true)
            .Insert(0, new TextWord("hello"), true);

        words.Undo();
        words.Undo();

        words.Redo();

        Assert.That(words.Text, Is.EqualTo("world"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(5));

        words.Redo();

        Assert.That(words.Text, Is.EqualTo("helloworld"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(10));
    }

    [Test]
    public static void Redo_Remove()
    {
        WordList words = new WordList()
            .Add(new TextWord("hello world"), true)
            .Remove(5, 5, true)
            .Remove(0, 6, true);

        words.Undo();
        words.Undo();

        words.Redo();

        // ReSharper disable once StringLiteralTypo
        Assert.That(words.Text, Is.EqualTo("hellod"));
        Assert.That(words.Count, Is.EqualTo(1));
        Assert.That(words.Length, Is.EqualTo(6));

        words.Redo();

        Assert.That(words.Text, Is.Empty);
        Assert.That(words.Count, Is.EqualTo(0));
        Assert.That(words.Length, Is.EqualTo(0));
    }
}
