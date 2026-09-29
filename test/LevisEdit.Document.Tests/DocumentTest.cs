namespace LevisEdit.Document.Tests;

[TestFixture]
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
    public static void WriteBinary()
    {
        LevisDocument document = new();
        document.DiskStorageFormat = LevisDocument.StorageFormat.Binary;
        document.Path = TemporaryRandomFilePath();
        document.Text = "hello world";
        document.Write();
    }

    [Test]
    public static void WriteJSON()
    {
        LevisDocument document = new();
        document.DiskStorageFormat = LevisDocument.StorageFormat.JSON;
        document.Path = TemporaryRandomFilePath();
        document.Text = "hello world";
        document.Write();
    }

    private static string TemporaryRandomFilePath()
    {
        return Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
    }
}
