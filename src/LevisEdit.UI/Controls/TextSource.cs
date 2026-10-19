using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public class TextSource : ITextSource
{
    private readonly WordList _wordList;
    private readonly int _fullStringLength;

    public TextSource(WordList wordList)
    {
        _wordList = wordList;
        _fullStringLength = 0;
        foreach (var word  in _wordList.Words)
        {
            _fullStringLength += word.GetLength;
        }
    }

    public TextRun GetTextRun(int textSourceCharacterIndex)
    {
        if (textSourceCharacterIndex >= _fullStringLength)
        {
            return new TextEndOfParagraph(1);
        }
        int currentIndex = 0;
        foreach (TextWord word in _wordList.Words)
        {
            if (word.Style == null)
            {
                word.Style = new TextStyle("default");
            }
            int wordEnd = currentIndex + word.GetLength();
            if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
            {
                int offsetInWord = textSourceCharacterIndex - currentIndex;
                string remainingText = word.Text.Substring(offsetInWord);
                Typeface typeface;
                if (word.Style.IsItalic)
                {
                    if (word.Style.IsBold)
                    {
                        typeface = new Typeface(word.Style.FontFamily, FontStyle.Italic, FontWeight.Bold);
                    }
                    else
                    {
                        typeface = new Typeface(word.Style.FontFamily, FontStyle.Italic);
                    }
                }
                else
                {
                    if (word.Style.IsBold)
                    {
                        typeface = new Typeface(word.Style.FontFamily, FontStyle.Normal, FontWeight.Bold);
                    }
                    else
                    {
                        typeface = new Typeface(word.Style.FontFamily);
                    }
                }

                TextDecorationCollection textDecorations = new TextDecorationCollection();
                if (word.Style.IsStrikethrough)
                {
                    textDecorations.Add(new TextDecoration{Location = TextDecorationLocation.Strikethrough});
                }

                if (word.Style.IsUnderline)
                {
                    textDecorations.Add(new TextDecoration{Location = TextDecorationLocation.Underline});
                }

                Color color = Color.FromArgb(word.Style.TextColor.A, word.Style.TextColor.R, word.Style.TextColor.G, word.Style.TextColor.B);
                Color backgroundColor = Color.FromArgb(word.Style.HighlightColor.A, word.Style.HighlightColor.R, word.Style.HighlightColor.G, word.Style.HighlightColor.B);
                var props = new GenericTextRunProperties(
                    typeface,
                    fontRenderingEmSize: word.Style.FontSize,
                    foregroundBrush: new SolidColorBrush(color),
                    backgroundBrush: new SolidColorBrush(backgroundColor),
                    textDecorations: textDecorations
                );

                return new TextCharacters(remainingText, props);
            }
            currentIndex = wordEnd;
        }

        return new TextEndOfParagraph(1);
    }
}
