using System.Drawing;

namespace LevisEdit.Document.Tests;

[TestFixture]
[Parallelizable]
public static class SerializationTest
{
    private static readonly string[] Extensions = [".levis", ".json"];

    [TestCaseSource(nameof(Extensions))]
    public static void RoundTripPreservesStylesAndWords(string extension)
    {
        string path = TemporaryRandomFilePath() + extension;
        try
        {
            LevisDocument document = new(includeDefaultStyles: true);
            TextStyle custom = new("Custom")
            {
                FontFamily = "Consolas, monospace",
                FontSize = 20.5,
                IsItalic = true,
                IsUnderline = true,
                IsStrikethrough = true,
                IsSuperscript = true,
                SpaceAbove = 0.0,
                SpaceBelow = 10.0,
                HighlightColor = Color.FromArgb(128, 255, 255, 0),
                TextColor = Color.FromArgb(255, 18, 52, 86)
            };
            document.AddStyle(custom);
            TextStyle title = (TextStyle)document.Styles.First(s => s.Name == "Title");
            document.Words.Add(new TextWord("Title text", title));
            document.Words.Add(new TextWord("unstyled "));
            document.Words.Add(new TextWord("custom \"quoted\" ✓", custom));
            document.Path = path;
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);

            Assert.That(loaded.Styles, Has.Count.EqualTo(document.Styles.Count));
            for (int i = 0; i < document.Styles.Count; i++)
                AssertStylesEqual((TextStyle)loaded.Styles[i], (TextStyle)document.Styles[i]);

            List<IWord> expected = document.Words.ToList();
            List<IWord> actual = loaded.Words.ToList();
            Assert.That(actual, Has.Count.EqualTo(expected.Count));
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.That(((TextWord)actual[i]).Text, Is.EqualTo(((TextWord)expected[i]).Text));
                Assert.That(actual[i].Style?.Id, Is.EqualTo(expected[i].Style?.Id));
                // Words must reference the document's own style instances
                if (actual[i].Style is not null)
                    Assert.That(loaded.Styles.Any(s => ReferenceEquals(s, actual[i].Style)), Is.True);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestCaseSource(nameof(Extensions))]
    public static void FuzzyTripPreservesStylesAndWords(string extension)
    {
        string path = TemporaryRandomFilePath() + extension;
        try
        {
            LevisDocument document = FuzzyGenerator.GenerateDocument();
            document.Path = path;
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);

            Assert.That(loaded.Styles, Has.Count.EqualTo(document.Styles.Count));
            for (int i = 0; i < document.Styles.Count; i++)
                AssertStylesEqual((TextStyle)loaded.Styles[i], (TextStyle)document.Styles[i]);

            List<IWord> expected = document.Words.ToList();
            List<IWord> actual = loaded.Words.ToList();
            Assert.That(actual, Has.Count.EqualTo(expected.Count));
            for (int i = 0; i < expected.Count; i++)
            {
                Assert.That(((TextWord)actual[i]).Text, Is.EqualTo(((TextWord)expected[i]).Text));
                Assert.That(actual[i].Style?.Id, Is.EqualTo(expected[i].Style?.Id));
                // Words must reference the document's own style instances
                if (actual[i].Style is not null)
                    Assert.That(loaded.Styles.Any(s => ReferenceEquals(s, actual[i].Style)), Is.True);
            }
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestCaseSource(nameof(Extensions))]
    public static void SaveLoadSaveIsStable(string extension)
    {
        string path = TemporaryRandomFilePath() + extension;
        try
        {
            LevisDocument document = new(includeDefaultStyles: true);
            document.Words.Add(new TextWord("hello ", (TextStyle)document.Styles[1]));
            document.Words.Add(new TextWord("world"));
            document.Path = path;
            document.Write();
            byte[] first = File.ReadAllBytes(path);

            DocumentJsonConverter.Read(path).Write();

            Assert.That(File.ReadAllBytes(path), Is.EqualTo(first));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [TestCaseSource(nameof(Extensions))]
    public static void FuzzySaveLoadSaveIsStable(string extension)
    {
        string path = TemporaryRandomFilePath() + extension;
        try
        {
            LevisDocument document = FuzzyGenerator.GenerateDocument();
            document.Path = path;
            document.Write();
            byte[] first = File.ReadAllBytes(path);

            DocumentJsonConverter.Read(path).Write();

            Assert.That(File.ReadAllBytes(path), Is.EqualTo(first));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void DeletedStyleIdsAreNotReusedAfterLoad()
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            LevisDocument document = new();
            TextStyle a = new("A"), b = new("B"), c = new("C");
            document.AddStyle(a);
            document.AddStyle(b);
            document.AddStyle(c);
            document.RemoveStyle(c);
            document.RemoveStyle(a);
            document.Path = path;
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);
            Assert.That(loaded.Styles.Select(s => (s.Id, s.Name)), Is.EqualTo(new[] { (1u, "B") }));

            TextStyle d = new("D");
            loaded.AddStyle(d);
            Assert.That(d.Id, Is.EqualTo(2u));
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void EmptyDocumentRoundTrips()
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            LevisDocument document = new() { Path = path };
            document.Write();

            LevisDocument loaded = DocumentJsonConverter.Read(path);
            Assert.That(loaded.Styles, Is.Empty);
            Assert.That(loaded.Words, Is.Empty);
            TextStyle style = new("First");
            loaded.AddStyle(style);
            Assert.That(style.Id, Is.EqualTo(0u));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private const string ValidStyle =
        """{"$type":"text","fontSize":12,"isBold":false,"isItalic":false,"isUnderline":false,"fontFamily":"Arial","isSubscript":false,"isSuperscript":false,"isStrikethrough":false,"highlightColor":"#00FFFFFF","textColor":"#FF000000","spaceAbove":4,"spaceBelow":4,"id":0,"name":"S","isInUse":false}""";

    private static readonly object[] InvalidDocuments =
    [
        new object[] { "unknown word type", $$"""{"styles":[],"words":[{"type":"image","text":"x","styleId":-1}]}""" },
        new object[] { "missing word type", $$"""{"styles":[],"words":[{"text":"x","styleId":-1}]}""" },
        new object[] { "missing word text", $$"""{"styles":[],"words":[{"type":"text","styleId":-1}]}""" },
        new object[] { "missing styleId", $$"""{"styles":[],"words":[{"type":"text","text":"x"}]}""" },
        new object[] { "extra word property", $$"""{"styles":[],"words":[{"type":"text","text":"x","styleId":-1,"bogus":1}]}""" },
        new object[] { "word text of wrong type", $$"""{"styles":[],"words":[{"type":"text","text":5,"styleId":-1}]}""" },
        new object[] { "null word", $$"""{"styles":[],"words":[null]}""" },
        new object[] { "unknown style reference", $$"""{"styles":[{{ValidStyle}}],"words":[{"type":"text","text":"x","styleId":7}]}""" },
        new object[] { "negative style reference", $$"""{"styles":[],"words":[{"type":"text","text":"x","styleId":-2}]}""" },
        new object[] { "duplicate style id", $$"""{"styles":[{{ValidStyle}},{{ValidStyle}}],"words":[]}""" },
        new object[] { "null style", $$"""{"styles":[null],"words":[]}""" },
        new object[] { "unknown style type", $$"""{"styles":[{"$type":"image","id":0,"name":"S"}],"words":[]}""" },
        new object[] { "unknown style property", $$"""{"styles":[{{ValidStyle.Replace("\"isInUse\"", "\"bogus\"")}}],"words":[]}""" },
        new object[] { "missing style name", $$"""{"styles":[{{ValidStyle.Replace(",\"name\":\"S\"", "")}}],"words":[]}""" },
        new object[] { "null style name", $$"""{"styles":[{{ValidStyle.Replace("\"name\":\"S\"", "\"name\":null")}}],"words":[]}""" },
        new object[] { "malformed color", $$"""{"styles":[{{ValidStyle.Replace("#FF000000", "black")}}],"words":[]}""" },
        new object[] { "legacy object color", $$"""{"styles":[{{ValidStyle.Replace("\"#FF000000\"", "{\"r\":0,\"g\":0,\"b\":0,\"a\":255}")}}],"words":[]}""" },
        new object[] { "missing styles", """{"words":[]}""" },
        new object[] { "missing words", """{"styles":[]}""" },
        new object[] { "styles not an array", """{"styles":{},"words":[]}""" },
        new object[] { "extra root property", """{"styles":[],"words":[],"bogus":1}""" },
        new object[] { "root not an object", """[]""" },
        new object[] { "truncated file", """{"styles":[""" },
    ];

    [TestCaseSource(nameof(InvalidDocuments))]
    public static void InvalidDocumentFailsToLoad(string description, string json)
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            File.WriteAllText(path, json);
            Assert.That(() => DocumentJsonConverter.Read(path), Throws.Exception, description);
        }
        finally
        {
            File.Delete(path);
        }
    }

    [Test]
    public static void ValidHandWrittenDocumentLoads()
    {
        string path = TemporaryRandomFilePath() + ".json";
        try
        {
            File.WriteAllText(path, $$"""{"styles":[{{ValidStyle}}],"words":[{"type":"text","text":"x","styleId":0}]}""");
            LevisDocument loaded = DocumentJsonConverter.Read(path);
            Assert.That(loaded.Words.Single().Style, Is.SameAs(loaded.Styles.Single()));
        }
        finally
        {
            File.Delete(path);
        }
    }

    private static void AssertStylesEqual(TextStyle actual, TextStyle expected)
    {
        Assert.Multiple(() =>
        {
            Assert.That(actual.Id, Is.EqualTo(expected.Id));
            Assert.That(actual.Name, Is.EqualTo(expected.Name));
            Assert.That(actual.FontFamily, Is.EqualTo(expected.FontFamily));
            Assert.That(actual.FontSize, Is.EqualTo(expected.FontSize));
            Assert.That(actual.IsBold, Is.EqualTo(expected.IsBold));
            Assert.That(actual.IsItalic, Is.EqualTo(expected.IsItalic));
            Assert.That(actual.IsUnderline, Is.EqualTo(expected.IsUnderline));
            Assert.That(actual.IsStrikethrough, Is.EqualTo(expected.IsStrikethrough));
            Assert.That(actual.IsSubscript, Is.EqualTo(expected.IsSubscript));
            Assert.That(actual.IsSuperscript, Is.EqualTo(expected.IsSuperscript));
            Assert.That(actual.SpaceAbove, Is.EqualTo(expected.SpaceAbove));
            Assert.That(actual.SpaceBelow, Is.EqualTo(expected.SpaceBelow));
            Assert.That(actual.HighlightColor.ToArgb(), Is.EqualTo(expected.HighlightColor.ToArgb()));
            Assert.That(actual.HighlightColor.IsEmpty, Is.EqualTo(expected.HighlightColor.IsEmpty));
            Assert.That(actual.TextColor.ToArgb(), Is.EqualTo(expected.TextColor.ToArgb()));
            Assert.That(actual.TextColor.IsEmpty, Is.EqualTo(expected.TextColor.IsEmpty));
        });
    }

    private static string TemporaryRandomFilePath()
    {
        return Path.Join(Path.GetTempPath(), Path.GetRandomFileName());
    }
}
