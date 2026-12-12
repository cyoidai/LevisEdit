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
                HighlightColor = LevisColor.FromArgb(128, 255, 255, 0),
                TextColor = LevisColor.FromArgb(255, 18, 52, 86)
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

    private const string ValidPageStyle =
        """{"color":{"color":null,"invertWhenDark":false},"margin":{"top":32,"bottom":32,"left":32,"right":32}}""";

    private const string ValidStyle =
        """{"$type":"text","id":0,"name":"S","fontFamily":"Arial","fontSize":12,"isBold":false,"isItalic":false,"isUnderline":false,"isStrikethrough":false,"isSubscript":false,"isSuperscript":false,"textColor":{"color":"#FF000000","invertWhenDark":false},"highlightColor":{"color":null,"invertWhenDark":false}}""";

    private static string DocumentJson(string styles = "", string words = "") =>
        $$"""{"pageStyle":{{ValidPageStyle}},"styles":[{{styles}}],"words":[{{words}}]}""";

    private static readonly object[] InvalidDocuments =
    [
        new object[] { "unknown word type", DocumentJson(words: """{"type":"video","text":"x","styleId":-1}""") },
        new object[] { "missing word type", DocumentJson(words: """{"text":"x","styleId":-1}""") },
        new object[] { "missing word text", DocumentJson(words: """{"type":"text","styleId":-1}""") },
        new object[] { "missing styleId", DocumentJson(words: """{"type":"text","text":"x"}""") },
        new object[] { "extra word property", DocumentJson(words: """{"type":"text","text":"x","styleId":-1,"bogus":1}""") },
        new object[] { "word text of wrong type", DocumentJson(words: """{"type":"text","text":5,"styleId":-1}""") },
        new object[] { "null word", DocumentJson(words: "null") },
        new object[] { "unknown style reference", DocumentJson(ValidStyle, """{"type":"text","text":"x","styleId":7}""") },
        new object[] { "negative style reference", DocumentJson(words: """{"type":"text","text":"x","styleId":-2}""") },
        new object[] { "duplicate style id", DocumentJson($"{ValidStyle},{ValidStyle}") },
        new object[] { "null style", DocumentJson("null") },
        new object[] { "unknown style type", DocumentJson("""{"$type":"bogus","id":0,"name":"S"}""") },
        new object[] { "unknown style property", DocumentJson(ValidStyle.Replace("\"name\":\"S\"", "\"name\":\"S\",\"bogus\":false")) },
        new object[] { "missing style name", DocumentJson(ValidStyle.Replace(",\"name\":\"S\"", "")) },
        new object[] { "null style name", DocumentJson(ValidStyle.Replace("\"name\":\"S\"", "\"name\":null")) },
        new object[] { "malformed color", DocumentJson(ValidStyle.Replace("\"#FF000000\"", "\"black\"")) },
        new object[] { "missing styles", $$"""{"pageStyle":{{ValidPageStyle}},"words":[]}""" },
        new object[] { "missing words", $$"""{"pageStyle":{{ValidPageStyle}},"styles":[]}""" },
        new object[] { "styles not an array", $$"""{"pageStyle":{{ValidPageStyle}},"styles":{},"words":[]}""" },
        new object[] { "extra root property", $$"""{"pageStyle":{{ValidPageStyle}},"styles":[],"words":[],"bogus":1}""" },
        new object[] { "root not an object", """[]""" },
        new object[] { "truncated file", $$"""{"pageStyle":{{ValidPageStyle}},"styles":[""" },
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
            File.WriteAllText(path, DocumentJson(ValidStyle, """{"type":"text","text":"x","styleId":0}"""));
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
