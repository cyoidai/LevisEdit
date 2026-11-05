using Avalonia;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public class TextSource : ITextSource
{
    private TextStyle _defaultStyle = new TextStyle("default");
    private readonly WordList _wordList;
    private readonly int _fullStringLength;

    public TextSource(WordList wordList)
    {
        _wordList = wordList;
        _fullStringLength = wordList.Length;
    }

    public TextRun GetTextRun(int textSourceCharacterIndex)
    {
        if (textSourceCharacterIndex >= _fullStringLength)
        {
            return new TextEndOfParagraph(1);
        }
        int currentIndex = 0;
        foreach (TextWord word in _wordList)
        {
            TextStyle style;
            if (word.Style == null)
            {
                style = _defaultStyle;
            }
            else
            {
                style = word.Style;
            }
            int wordEnd = currentIndex + word.Length;
            if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
            {
                int offsetInWord = textSourceCharacterIndex - currentIndex;
                string remainingText = word.Text.Substring(offsetInWord);
                Typeface typeface;
                if (style.IsItalic)
                {
                    if (style.IsBold)
                    {
                        typeface = new Typeface(style.FontFamily, FontStyle.Italic, FontWeight.Bold);
                    }
                    else
                    {
                        typeface = new Typeface(style.FontFamily, FontStyle.Italic);
                    }
                }
                else
                {
                    if (style.IsBold)
                    {
                        typeface = new Typeface(style.FontFamily, FontStyle.Normal, FontWeight.Bold);
                    }
                    else
                    {
                        typeface = new Typeface(style.FontFamily);
                    }
                }

                TextDecorationCollection textDecorations = new TextDecorationCollection();
                if (style.IsStrikethrough)
                {
                    textDecorations.Add(new TextDecoration{Location = TextDecorationLocation.Strikethrough});
                }

                if (style.IsUnderline)
                {
                    textDecorations.Add(new TextDecoration{Location = TextDecorationLocation.Underline});
                }

                Color color;
                if (style.TextColor.IsEmpty)
                {
                    if (Application.Current is null)
                        throw new InvalidOperationException("No Avalonia application started");
                    if (Application.Current.ActualThemeVariant == ThemeVariant.Dark)
                    {
                        color = Color.FromRgb(255, 255, 255);
                    }
                    else
                    {
                        color =  Color.FromRgb(0, 0, 0);
                    }
                }
                else
                {
                    color = Color.FromArgb(style.TextColor.A, style.TextColor.R, style.TextColor.G, style.TextColor.B);

                }
                Color backgroundColor = Color.FromArgb(style.HighlightColor.A, style.HighlightColor.R, style.HighlightColor.G, style.HighlightColor.B);
                var props = new GenericTextRunProperties(
                    typeface,
                    fontRenderingEmSize: style.FontSize,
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
