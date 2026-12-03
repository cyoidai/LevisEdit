namespace LevisEdit.Document.Converters;

public static class PlaintextToLevisDocumentConverter
{
    public static LevisDocument Read(string filePath)
    {
        using StreamReader reader = new(filePath);
        return Read(reader);
    }

    public static LevisDocument Read(StreamReader reader)
    {
        var document = new LevisDocument(includeDefaultStyles: true);
        string? line = reader.ReadLine();
        while (line is not null)
        {
            line = line.Replace("\t", "    ");
            document.Add(new TextWord(line + "\n"));
            line = reader.ReadLine();
        }
        return document;
    }
}
