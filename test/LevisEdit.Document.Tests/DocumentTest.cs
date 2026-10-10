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
            document.Path = TemporaryRandomFilePath();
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

            LevisDocument document1 = new LevisDocument(document.Path);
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
        string path = TemporaryRandomFilePath();
        try
        {
            LevisDocument document = new();
            document.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
            document.Path = path+".json";
            document.Text = "hello world";
            document.Write();

            LevisDocument document1 = new LevisDocument(document.Path);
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

    private static string TemporaryRandomFilePath()
    {
        return Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
    }
}
