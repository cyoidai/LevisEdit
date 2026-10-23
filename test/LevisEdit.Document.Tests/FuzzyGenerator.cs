using System.Security.Cryptography;

namespace LevisEdit.Document.Tests;

public static class FuzzyGenerator
{
    public static LevisDocument ReturnDocument;
    public static uint StyleCount = 0;
    public static List<IStyle> Styles = new List<IStyle>();
    private static IStyle GenerateStyle(int selection)
    {
        switch (selection)
        {
            case 0:
                TextStyle ts = new TextStyle("style" + StyleCount++);
                ts.FontSize = Random.Shared.Next(8, 20);
                ts.IsBold = Random.Shared.Next(0, 2) == 0;
                ts.IsItalic = Random.Shared.Next(0, 2) == 0;
                ts.IsUnderline = Random.Shared.Next(0, 2) == 0;
                Styles.Add(ts);
                ReturnDocument.AddStyle(ts);
                return ts;
        }

        return null;
    }

    private static IWord GenerateWord()
    {
        int types = 1;
        int selection = Random.Shared.Next(0, types);
        IStyle? style = null;
        switch (selection)
        {
            case 0:

                if (!Styles.Any() || Random.Shared.Next(0, 5) == 0)
                {
                    style = GenerateStyle(selection);
                }
                else
                {
                    int index = Random.Shared.Next(0, Styles.Count - 1);
                    int b = 0;
                    while (Styles[index].GetType() != typeof(TextWord))
                    {
                        index=(index + 1) % Styles.Count;
                        b++;
                        if (b > Styles.Count)
                        {
                            style = GenerateStyle(selection);
                            break;
                        }
                    }

                    if (style == null)
                    {
                        style = Styles[index];
                    }
                }
                int length = Random.Shared.Next(100, 10000);
                string allowedChars = "abcdefghijklmnopqrstuvwxyzABCDEFGHIJKLMNOPQRSTUVWXYZ0123456789!@#$%^&*()";
                string text = RandomNumberGenerator.GetString(allowedChars, length);
                return new TextWord(text, (TextStyle)style);
        }
        return null;
    }

    public static LevisDocument GenerateDocument()
    {
        ReturnDocument = new();
        for (int i = 0; i < Random.Shared.Next(3000, 10000); i++)
        {
            ReturnDocument.Words.Add(GenerateWord());
        }
        return ReturnDocument;
    }
}
