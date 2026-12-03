using System.Text;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document.Tests;

[TestFixture]
public static class DocumentPlaintextConverterTest
{
    [Test]
    public static void Read()
    {
        MemoryStream stream = new();
        stream.Write(Encoding.UTF8.GetBytes("Hello world!"));
        stream.Seek(offset: 0, SeekOrigin.Begin);

        using StreamReader reader = new(stream);
        LevisDocument document = PlaintextToLevisDocumentConverter.Read(reader);

        Assert.That(document.Text, Is.EqualTo("Hello world!\n"));
        Assert.That(document.Length, Is.EqualTo(13));
    }
}
