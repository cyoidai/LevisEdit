using System.Security.Cryptography;

namespace LevisEdit.Document.Tests;

public static class FuzzyGenerator
{
    private enum Types
    {
        TEXT = 0,
        IMAGE = 1,
    }

    private static IStyle GenerateStyle(int selection, LevisDocument document)
    {
        switch (selection)
        {
            //default==case TEXT
            default:
                TextStyle ts = new TextStyle("style" + document.Styles.Count);
                ts.FontSize = Random.Shared.Next(8, 20);
                ts.IsBold = Random.Shared.Next(0, 2) == 0;
                ts.IsItalic = Random.Shared.Next(0, 2) == 0;
                ts.IsUnderline = Random.Shared.Next(0, 2) == 0;
                document.AddStyle(ts);
                return ts;
        }
    }


    private static IWord GenerateWord(LevisDocument document)
    {
        int selection = Random.Shared.Next(0, Enum.GetNames(typeof(Types)).Length);
        IStyle? style = null;
        switch (selection)
        {
            //default==case TEXT
            default:
                if (!document.Styles.Any() || Random.Shared.Next(0, 5) == 0)
                {
                    style = GenerateStyle(selection,document);
                }
                else
                {
                    int index = Random.Shared.Next(0, document.Styles.Count - 1);
                    int b = 0;
                    while (document.Styles[index].GetType() != typeof(TextWord))
                    {
                        index = (index + 1) % document.Styles.Count;
                        b++;
                        if (b > document.Styles.Count)
                        {
                            style = GenerateStyle(selection,document);
                            break;
                        }
                    }

                    if (style == null)
                    {
                        style = document.Styles[index];
                    }
                }
                int length = Random.Shared.Next(100, 10000);
                string allowedChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()";
                string text = RandomNumberGenerator.GetString(allowedChars, length);
                return new TextWord(text, (TextStyle)style);
        }
    }

    public static LevisDocument GenerateDocument()
    {
        LevisDocument returnDocument = new();
        for (int i = 0; i < Random.Shared.Next(3000, 10000); i++)
        {
            returnDocument.Words.Add(GenerateWord(returnDocument));
        }
        return returnDocument;
    }
}
