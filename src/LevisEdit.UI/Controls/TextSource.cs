using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public class TextSource : ITextSource
{
    private static readonly TextStyle _defaultStyle = new("default");
    private readonly WordList _wordList;
    private readonly int _fullStringLength;
    private readonly ThemeVariant _themeVariant;
    public readonly List<int> SpacingChanges = new List<int>(); 
    

    public TextSource(WordList wordList, ThemeVariant themeVariant)
    {
        _wordList = wordList;
        _fullStringLength = wordList.Length;
        _themeVariant = themeVariant;
    }

    public TextRun GetTextRun(int textSourceCharacterIndex)
    {
        if (textSourceCharacterIndex >= _fullStringLength)
        {
            return new TextEndOfParagraph(1);
        }
        var currentIndex = 0;
        foreach (TextWord word in _wordList)
        {
            var wordEnd = currentIndex + word.Length;
            if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
            {
                var offsetInWord = textSourceCharacterIndex - currentIndex;

                if (word.Text[offsetInWord] == '\n')
                {
                    return new TextEndOfLine(1);
                }
                if (word.Text[offsetInWord] == '\r')
                {
                    if (offsetInWord + 1 < word.Text.Length && word.Text[offsetInWord + 1] == '\n')
                    {
                        return new TextEndOfLine(2);
                    }
                    return new TextEndOfLine(1);
                }
                var nextNewline = word.Text.IndexOfAny(new[] { '\n', '\r' }, offsetInWord);
                string textSegment;

                if (nextNewline == -1)
                {
                    textSegment = word.Text.Substring(offsetInWord);
                }
                else
                {
                    int segmentLength = nextNewline - offsetInWord;
                    textSegment = word.Text.Substring(offsetInWord, segmentLength);
                }

                TextStyle style = word.Style ?? _defaultStyle;
                Typeface typeface = new
                (
                    fontFamilyName: style.FontFamily,
                    style: style.IsItalic ? FontStyle.Italic : FontStyle.Normal,
                    weight: style.IsBold ? FontWeight.Bold : FontWeight.Normal
                );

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
                    if (_themeVariant == ThemeVariant.Light)
                    {
                        color = Color.FromRgb(0, 0, 0);
                    }
                    else if (_themeVariant == ThemeVariant.Dark)
                    {
                        color = Color.FromRgb(255, 255, 255);
                    }
                    else
                    {
                        throw new InvalidOperationException("Invalid theme variant");
                    }
                }
                else
                {
                    color = Utils.ToAvaloniaColor(style.TextColor);
                }
                Color backgroundColor = Utils.ToAvaloniaColor(style.HighlightColor);
                var props = new GenericTextRunProperties(
                    typeface,
                    fontRenderingEmSize: style.FontSize,
                    foregroundBrush: new SolidColorBrush(color),
                    backgroundBrush: new SolidColorBrush(backgroundColor),
                    textDecorations: textDecorations
                );

                return new TextCharacters(textSegment, props);
            }
            currentIndex = wordEnd;
        }

        return new TextEndOfParagraph(1);
    }
}