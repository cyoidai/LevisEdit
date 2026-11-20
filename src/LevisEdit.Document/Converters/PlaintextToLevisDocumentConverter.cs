namespace LevisEdit.Document.Converters;

public static class PlaintextToLevisDocumentConverter
{
    public static LevisDocument ConvertFileToDocument(string filePath)
    {
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException("The specified text file was not found.", filePath);
        }

        var converted = new LevisDocument(true);
        var index = 0;

        foreach (var line in File.ReadLines(filePath))
        {
            var newLine = line.Replace("\t", "    ");
            converted.Insert(index, new TextWord(newLine));
            index += newLine.Length;

            converted.Insert(index, new TextWord("\n"));
            index++;
        }

        return converted;
    }
}