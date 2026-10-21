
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
            .Append(new TextWord("hello"))
            .Append(new TextWord(" "))
            .Append(new TextWord("world"));
        words.Clear();
        Assert.That(words.Text, Is.Empty);
        Assert.That(words, Is.Empty);
        Assert.That(words, Has.Count.EqualTo(0));
    }

    [Test]
    public static void AppendText()
    {
        WordList words = new WordList()
            .Append(new TextWord("hello"))
            .Append(new TextWord(" "))
            .Append(new TextWord("world"));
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
}
