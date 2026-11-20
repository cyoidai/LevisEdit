namespace LevisEdit.Document.Converters;

public class PlaintextToLevisDocumentConverter
{
    private readonly string _filePath;
    private readonly LevisDocument _converted;
    
    public PlaintextToLevisDocumentConverter(string filePath)
    {
        var extension = Path.GetExtension(filePath);
        if (extension != ".txt")
        {
            throw new ArgumentException($"File {filePath} is not a text file.");
        }
        if (!File.Exists(filePath))
        {
            throw new FileNotFoundException(filePath);
        }
        _filePath = filePath;
        _converted = new LevisDocument(true);
    }

    public LevisDocument ConvertFileToDocument()
    {
        var index = 0;
        foreach (var line in File.ReadLines(_filePath) )
        {
            var newLine = line;
            newLine = newLine.Replace("\t", "    ");
            _converted.Insert(index, new TextWord(newLine));
            index += newLine.Length;
            _converted.Insert(index, new TextWord("\n"));
            index++;
        }
        return _converted;
    }
}