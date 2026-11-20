namespace LevisEdit.Document.Converters;

public static class PlaintextToLevisDocumentConverter
{
    public static LevisDocument Read(string filePath)
    {
        var document = new LevisDocument(includeDefaultStyles: true);
        foreach (var line in File.ReadLines(filePath))
        {
            var newLine = line.Replace("\t", "    ");
            document.Add(new TextWord(newLine));
            document.Add(new TextWord("\n"));
        }
        return document;
    }
}
