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

            LevisDocument document1 = new();
            document1.DiskStorageFormat = LevisDocument.StorageFormat.Binary;
            document1.Path = path;
            document1.Read();
            Assert.That(document.Text, Is.EqualTo("hello world"));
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
            document.Path = path;
            document.Text = "hello world";
            document.Write();

            LevisDocument document1 = new();
            document1.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
            document1.Path = path;
            document1.Read();
            Assert.That(document1.Text, Is.EqualTo("hello world"));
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
