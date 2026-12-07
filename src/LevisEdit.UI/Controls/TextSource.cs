using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using LevisEdit.Document;
using LevisEdit.UI.Converters;

namespace LevisEdit.UI.Controls;

public class TextSource : ITextSource
{
    private readonly TextStyle _defaultStyle = new("default");
    private readonly WordList _wordList;
    private readonly int _fullStringLength;
    private readonly ThemeVariant _themeVariant;
    private readonly GenericTextRunProperties _imageProps = new(
        typeface: new Typeface(FontFamily.Default),
        fontRenderingEmSize: 14.0,
        textDecorations: null,
        foregroundBrush: Brushes.Black);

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
        foreach (IWord word in _wordList)
        {
            if (word is TextWord textWord)
            {
                var wordEnd = currentIndex + textWord.Length;
                if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
                {
                    var offsetInWord = textSourceCharacterIndex - currentIndex;
                    if (textWord.Text[offsetInWord] == '\n')
                    {
                        return new TextEndOfLine(1);
                    }

                    if (textWord.Text[offsetInWord] == '\r')
                    {
                        if (offsetInWord + 1 < textWord.Text.Length && textWord.Text[offsetInWord + 1] == '\n')
                        {
                            return new TextEndOfLine(2);
                        }

                        return new TextEndOfLine(1);
                    }

                    var nextNewline = textWord.Text.IndexOfAny(new[] { '\n', '\r' }, offsetInWord);
                    string textSegment;

                    if (nextNewline == -1)
                    {
                        textSegment = textWord.Text.Substring(offsetInWord);
                    }
                    else
                    {
                        var segmentLength = nextNewline - offsetInWord;
                        textSegment = textWord.Text.Substring(offsetInWord, segmentLength);
                    }

                    TextStyle style = textWord.Style ?? _defaultStyle;
                    Typeface typeface = new
                    (
                        fontFamilyName: style.FontFamily,
                        style: style.IsItalic ? FontStyle.Italic : FontStyle.Normal,
                        weight: style.IsBold ? FontWeight.Bold : FontWeight.Normal
                    );

                    TextDecorationCollection textDecorations = new TextDecorationCollection();
                    if (style.IsStrikethrough)
                    {
                        textDecorations.Add(new TextDecoration { Location = TextDecorationLocation.Strikethrough });
                    }

                    if (style.IsUnderline)
                    {
                        textDecorations.Add(new TextDecoration { Location = TextDecorationLocation.Underline });
                    }

                    var foregroundColor = style.TextColor.IsEmpty
                        ? (_themeVariant == ThemeVariant.Dark ? Colors.White : Colors.Black)
                        : Utils.ToAvaloniaColor(style.TextColor, _themeVariant);
                    var backgroundColor = Utils.ToAvaloniaColor(style.HighlightColor, _themeVariant);
                    var props = new GenericTextRunProperties(
                        typeface,
                        fontRenderingEmSize: style.FontSize,
                        foregroundBrush: new SolidColorBrush(foregroundColor),
                        backgroundBrush: new SolidColorBrush(backgroundColor),
                        textDecorations: textDecorations
                    );

                    return new TextCharacters(textSegment, props);
                }

                currentIndex = wordEnd;
            }else if (word is ImageWord imageWord)
            {
                var wordEnd = currentIndex + imageWord.Length;
                if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
                {
                    if (String.IsNullOrEmpty(imageWord.ImagePath) || String.IsNullOrWhiteSpace(imageWord.ImagePath))
                    {
                        return new EmptyImageTextRun(_imageProps, 0);
                    }

                    //We need to know how we store files so we can resolve a full path here
                    using var stream = new FileStream(imageWord.ImagePath, FileMode.Open, FileAccess.Read,
                        FileShare.Read);
                    var (width, height) = imageWord.Style is not null
                        ? (imageWord.Style.Width, imageWord.Style.Height)
                        : (5, 5);
                    Size imageSize = new Size(width, height);
                    return new ImageTextRun(new Bitmap(stream), imageSize, _imageProps);
                }
                currentIndex = wordEnd;
            }
            else if (word is TemporaryImageWord temporaryImageWord)
            {
                var wordEnd = currentIndex + temporaryImageWord.Length;
                if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
                {
                    if (!AvaloniaImageConverter.TryCreateAvaloniaImage(temporaryImageWord, out IImage? image,
                            out Size size) || image is null)
                    {
                        return new EmptyImageTextRun(_imageProps, length: temporaryImageWord.Length);
                    }

                    return new ImageTextRun(image, size, _imageProps);
                }
                currentIndex = wordEnd;
            }
            else
            {
                throw new NotImplementedException();
            }
        }

        return new TextEndOfParagraph(1);
    }
}

public sealed class ImageTextRun : DrawableTextRun
{
    private readonly IImage _image;
    private readonly Rect _imageRect;

    public ImageTextRun(IImage image, Size size, TextRunProperties properties, int length = 1)
    {
        _image = image;
        Size = size;
        Properties = properties;
        Length = length;
        _imageRect = new Rect(size);
    }

    public override int Length { get; }

    public override Size Size { get; }

    public override double Baseline => Size.Height;

    public override TextRunProperties Properties { get; }

    public override void Draw(DrawingContext drawingContext, Point origin)
    {
        drawingContext.DrawImage(_image, _imageRect.Translate(origin));
    }
}

public sealed class EmptyImageTextRun : DrawableTextRun
{
    public EmptyImageTextRun(TextRunProperties properties, int length = 1)
    {
        Properties = properties;
        Length = length;
    }

    public override int Length { get; }

    public override Size Size => default;

    public override double Baseline => 0;

    public override TextRunProperties Properties { get; }

    public override void Draw(DrawingContext drawingContext, Point origin)
    {
    }
}
