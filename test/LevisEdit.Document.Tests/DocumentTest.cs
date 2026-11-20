using System.Drawing;
using Microsoft.VisualBasic.CompilerServices;

namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class DocumentTest
{
    [Test]
    public static void SetAndRetrieveText()
    {
        LevisDocument document = new();
        document.Text = "hello world";
        Assert.That(document.Text, Is.EqualTo("hello world"));
    }

    [Test]
    public static void SaveBinary()
    {
        string path = TemporaryRandomFilePath();
        try
        {
            LevisDocument document = new();
            document.DiskStorageFormat = LevisDocument.StorageFormat.Binary;
            document.Path = path;
            document.Text = "hello world";
            document.Write();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void SaveJSON()
    {
        string path = TemporaryRandomFilePath();
        try
        {
            LevisDocument document = new();
            document.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
            document.Path = path;
            document.Text = "hello world";
            document.Write();
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void SaveThenLoadBinary()
    {
        string path = TemporaryRandomFilePath();
        try
        {
            LevisDocument document = new();
            document.DiskStorageFormat = LevisDocument.StorageFormat.Binary;
            document.Path = path;
            document.Text = "hello world";
            document.Write();

            LevisDocument document1 = DocumentJsonConverter.Read(document.Path);
            Assert.That(document1.Text, Is.EqualTo("hello world"));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void SaveThenLoadJSON()
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            LevisDocument document = new();
            document.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
            document.Path = path;
            document.Text = "hello world";
            document.Write();

            LevisDocument document1 = DocumentJsonConverter.Read(path);
            Assert.That(document1.Text, Is.EqualTo("hello world"));
        }
        finally
        {
            File.Delete(path);
        }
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
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            LevisDocument document = new(includeDefaultStyles: true) { Path = path };
            document.Write();
            Assert.That(document.IsDirty, Is.False);

            bool? dirtyEvent = null;
            document.IsDirtyChanged += (_, isDirty) => dirtyEvent = isDirty;
            ((TextStyle)document.Styles[0]).TextColor = 

            Assert.That(document.IsDirty, Is.True);
            Assert.That(dirtyEvent, Is.True);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void LoadedDocumentTracksStyleChanges()
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            LevisDocument document = new(includeDefaultStyles: true) { Path = path };
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);
            Assert.That(loaded.IsDirty, Is.False);

            IStyle? modified = null;
            loaded.StyleModified += (_, style) => modified = style;
            TextStyle style = (TextStyle)loaded.Styles[0];
            style.TextColor = Color.FromArgb(255, 18, 52, 86);

            Assert.That(modified, Is.SameAs(style));
            Assert.That(loaded.IsDirty, Is.True);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestCase(".json")]
    [TestCase(".levis")]
    public static void TextColorChangesSurviveSaveAndLoad(string extension)
    {
        string path = TemporaryRandomFilePath() + extension;
        try
        {
            LevisDocument document = new(includeDefaultStyles: true) { Path = path };
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);
            ((TextStyle)loaded.Styles[0]).TextColor = Color.FromArgb(255, 18, 52, 86);
            loaded.Write();

            TextStyle colored = (TextStyle)DocumentJsonConverter.Read(path).Styles[0];
            Assert.That(colored.TextColor.IsEmpty, Is.False);
            Assert.That(colored.TextColor.ToArgb(), Is.EqualTo(Color.FromArgb(255, 18, 52, 86).ToArgb()));

            LevisDocument reloaded = DocumentJsonConverter.Read(path);
            ((TextStyle)reloaded.Styles[0]).TextColor = Color.Empty;
            reloaded.Write();

            Assert.That(((TextStyle)DocumentJsonConverter.Read(path).Styles[0]).TextColor.IsEmpty, Is.True);
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static string TemporaryRandomFilePath()
    {
        return Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
    }
}
