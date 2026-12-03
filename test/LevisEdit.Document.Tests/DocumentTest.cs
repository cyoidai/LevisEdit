using System.Drawing;

namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class DocumentTest
{
    [Test]
    public static void SetAndGetText()
    {
        LevisDocument document = new();
        document.Text = "hello world";
        Assert.That(document.Text, Is.EqualTo("hello world"));
    }

    [Test]
    public static void WriteTemporaryThrows()
    {
        LevisDocument document = new();
        Assert.Throws<InvalidOperationException>(() => document.Write());
    }

    [Test]
    public static void Write()
    {
        using MemoryStream stream = new();
        LevisDocument document = new();
        document.Text = "hello world";
        document.Write(stream);
    }

    [Test]
    public static void WriteRead()
    {
        using MemoryStream stream = new();

        LevisDocument document = new();
        document.Text = "hello world";
        document.Write(stream);

        stream.Seek(0, SeekOrigin.Begin);

        LevisDocument document1 = LevisDocument.Read(stream);
        Assert.That(document1.Text, Is.EqualTo("hello world"));
    }

    [Test]
    public static void AddAndRemoveStyle()
    {
        LevisDocument document = new();
        TextStyle style = new("my style");
        document.AddStyle(style);
        Assert.That(document.Styles, Has.Count.EqualTo(1));
        document.RemoveStyle(style);
        Assert.That(document.Styles, Has.Count.EqualTo(0));
    }

    [Test]
    public static void StyleChangeMarksSavedDocumentDirty()
    {
        using MemoryStream stream = new();

        LevisDocument document = new(includeDefaultStyles: true);
        document.Write(stream);
        Assert.That(document.IsDirty, Is.False);

        bool? dirtyEvent = null;
        document.IsDirtyChanged += (_, isDirty) => dirtyEvent = isDirty;
        ((TextStyle)document.Styles[0]).TextColor = LevisColor.FromArgb(255, 18, 52, 86);

        Assert.That(document.IsDirty, Is.True);
        Assert.That(dirtyEvent, Is.True);
    }

    [Test]
    public static void LoadedDocumentTracksStyleChanges()
    {
        using MemoryStream stream = new();

        LevisDocument document = new(includeDefaultStyles: true);
        document.Write(stream);

        stream.Seek(offset: 0, SeekOrigin.Begin);

        LevisDocument loaded = LevisDocument.Read(stream);
        Assert.That(loaded.IsDirty, Is.False);

        IStyle? modified = null;
        loaded.StyleModified += (_, style) => modified = style;
        TextStyle style = (TextStyle)loaded.Styles[0];
        style.TextColor = LevisColor.FromArgb(255, 18, 52, 86);

        Assert.That(modified, Is.SameAs(style));
        Assert.That(loaded.IsDirty, Is.True);
    }

    public static void TextColorChangesSurviveSaveAndLoad()
    {
        using MemoryStream stream = new();

        LevisDocument document = new(includeDefaultStyles: true);
        document.Write(stream);

        stream.Seek(offset: 0, SeekOrigin.Begin);

        LevisDocument loaded = LevisDocument.Read(stream);
        ((TextStyle)loaded.Styles[0]).TextColor = LevisColor.FromArgb(255, 18, 52, 86);
        loaded.Write(stream);

        stream.Seek(offset: 0, SeekOrigin.Begin);

        TextStyle colored = (TextStyle)LevisDocument.Read(stream).Styles[0];
        Assert.That(colored.TextColor.IsEmpty, Is.False);
        Assert.That(colored.TextColor.ToArgb(), Is.EqualTo(Color.FromArgb(255, 18, 52, 86).ToArgb()));

        stream.Seek(offset: 0, SeekOrigin.Begin);

        LevisDocument reloaded = LevisDocument.Read(stream);
        ((TextStyle)reloaded.Styles[0]).TextColor = LevisColor.Empty;
        reloaded.Write(stream);

        stream.Seek(offset: 0, SeekOrigin.Begin);

        Assert.That(((TextStyle)LevisDocument.Read(stream).Styles[0]).TextColor.IsEmpty, Is.True);
    }
}
