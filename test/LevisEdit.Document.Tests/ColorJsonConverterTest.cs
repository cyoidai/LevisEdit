using System.Drawing;
using System.Text.Json;
using LevisEdit.Document.Converters;

namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class ColorJsonConverterTest
{
    private static readonly JsonSerializerOptions s_options = new();

    static ColorJsonConverterTest()
    {
        s_options.Converters.Add(new ColorJsonConverter());
    }

    [Test]
    public static void Read()
    {
        string value = "null";
        Color color = JsonSerializer.Deserialize<Color>(value, s_options);
        Assert.That(color.IsEmpty, Is.True);
    }

    [Test]
    public static void Read1()
    {
        string value = "\"#FFFFFFFF\"";
        Color color = JsonSerializer.Deserialize<Color>(value, s_options);
        Assert.That(color.ToArgb(), Is.EqualTo(unchecked((int)0xFFFFFFFF)));
    }

    [Test]
    public static void Write()
    {
        Color color = Color.Empty;
        string value = JsonSerializer.Serialize(color, s_options);
        Assert.That(value, Is.EqualTo("null"));
    }

    [Test]
    public static void Write1()
    {
        Color color = Color.White;
        string value = JsonSerializer.Serialize(color, s_options);
        Assert.That(value, Is.EqualTo("\"#FFFFFFFF\""));
    }
}
