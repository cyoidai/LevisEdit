using System.Text.Json;

namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class LevisColorJsonConverterTest
{
    [Test]
    public static void Read()
    {
        string json = "{\"Color\":null,\"InvertWhenDark\":false}";
        LevisColor color = JsonSerializer.Deserialize<LevisColor>(json);

        Assert.That(color.IsEmpty, Is.True);
        Assert.That(color.InvertWhenDark, Is.False);
    }

    [Test]
    public static void Read1()
    {
        string json = "{\"Color\":\"#67676767\",\"InvertWhenDark\":true}";
        LevisColor color = JsonSerializer.Deserialize<LevisColor>(json);

        Assert.That(color.Color.ToArgb(), Is.EqualTo(0x67676767));
        Assert.That(color.InvertWhenDark, Is.True);
    }

    [Test]
    public static void Write()
    {
        LevisColor color = LevisColor.Empty;
        string json = JsonSerializer.Serialize(color);
        Assert.That(json, Is.EqualTo("{\"Color\":null,\"InvertWhenDark\":false}"));
    }

    [Test]
    public static void Write1()
    {
        LevisColor color = LevisColor.FromArgb(0x67, 0x67, 0x67, 0x67, invertWhenDark: true);
        string json = JsonSerializer.Serialize(color);
        Assert.That(json, Is.EqualTo("{\"Color\":\"#67676767\",\"InvertWhenDark\":true}"));
    }
}
