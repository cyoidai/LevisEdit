using Avalonia;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.Styling;
using LevisEdit.Document;
using LevisEdit.UI.Converters;
using IStyle = LevisEdit.Document.IStyle;

namespace LevisEdit.UI.Controls;

public class TextSource(WordList wordList, ThemeVariant themeVariant) : ITextSource
{
    private readonly TextStyle _defaultStyle = new("default");
    private readonly int _fullStringLength = wordList.Length;

    private readonly GenericTextRunProperties _imageProps = new(
        typeface: new Typeface(FontFamily.Default),
        fontRenderingEmSize: 14.0,
        textDecorations: null,
        foregroundBrush: Brushes.Black);

    public TextRun GetTextRun(int textSourceCharacterIndex)
    {
        if (textSourceCharacterIndex >= _fullStringLength)
        {
            return new TextEndOfParagraph(1);
        }
        var currentIndex = 0;
        foreach (IWord word in wordList)
        {
            switch (word)
            {
                case TextWord textWord:
                {
                    var wordEnd = currentIndex + textWord.Length;
                    if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
                    {
                        var offsetInWord = textSourceCharacterIndex - currentIndex;
                        if (textWord.Text[offsetInWord] == '\n')
                        {
                            return new TextEndOfLine();
                        }

                        if (textWord.Text[offsetInWord] == '\r')
                        {
                            if (offsetInWord + 1 < textWord.Text.Length && textWord.Text[offsetInWord + 1] == '\n')
                            {
                                return new TextEndOfLine(2);
                            }

                            return new TextEndOfLine();
                        }

                        var nextNewline = textWord.Text.IndexOfAny(['\n', '\r'], offsetInWord);
                        string textSegment;

                        if (nextNewline == -1)
                        {
                            textSegment = textWord.Text[offsetInWord..];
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
                            ? (themeVariant == ThemeVariant.Dark ? Colors.White : Colors.Black)
                            : Utils.ToAvaloniaColor(style.TextColor, themeVariant);
                        var backgroundColor = Utils.ToAvaloniaColor(style.HighlightColor, themeVariant);
                        var props = new StyledTextRunProperties(
                            typeface,
                            fontRenderingEmSize: style.FontSize,
                            foregroundBrush: new SolidColorBrush(foregroundColor),
                            backgroundBrush: new SolidColorBrush(backgroundColor),
                            textDecorations: textDecorations,
                            style: style
                        );
                        
                        return new TextCharacters(textSegment, props);
                    }

                    currentIndex = wordEnd;
                    break;
                }
                case ImageWord imageWord:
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
                        var style = imageWord.Style;
                        Size imageSize = new Size(style.Width, style.Height);
                        return new ImageTextRun(new Bitmap(stream), imageSize, _imageProps, style);
                    }
                    currentIndex = wordEnd;
                    break;
                }
                case TemporaryImageWord temporaryImageWord:
                {
                    var wordEnd = currentIndex + temporaryImageWord.Length;
                    if (textSourceCharacterIndex >= currentIndex && textSourceCharacterIndex < wordEnd)
                    {
                        if (!AvaloniaImageConverter.TryCreateAvaloniaImage(temporaryImageWord, out IImage? image,
                                out Size size) || image is null)
                        {
                            return new EmptyImageTextRun(_imageProps, length: temporaryImageWord.Length);
                        }

                        return new ImageTextRun(image, size, _imageProps, temporaryImageWord.Style);
                    }
                    currentIndex = wordEnd;
                    break;
                }
                default:
                    throw new NotImplementedException();
            }
        }

        return new TextEndOfParagraph(1);
    }
}

#region CUSTOM_TEXT_RUNS

public interface IStyledRunProperties
{
    IStyle? Style { get; }
}

public sealed class StyledTextRunProperties(
    Typeface typeface,
    double fontRenderingEmSize,
    IBrush? foregroundBrush,
    IBrush? backgroundBrush,
    TextDecorationCollection? textDecorations,
    IStyle? style)
    : GenericTextRunProperties(typeface,
        fontRenderingEmSize: fontRenderingEmSize,
        foregroundBrush: foregroundBrush,
        backgroundBrush: backgroundBrush,
        textDecorations: textDecorations), IStyledRunProperties
{
    public IStyle? Style { get; } = style;
}

public sealed class ImageTextRun : DrawableTextRun
{
    private readonly IImage _image;
    private readonly Rect _imageRect;
    private readonly double _outlinePad;

    public ImageTextRun(IImage image, Size size, TextRunProperties properties, ImageStyle style, int length = 1)
    {
        _image = image;
        Style =  style;
        Properties = properties;
        Length = length;
        _outlinePad = Style.OutlineWidth > 0 ?  Style.OutlineWidth : 0.0;
        var padTwice = _outlinePad * 2.0;
        Size = new Size(size.Width + padTwice, size.Height + padTwice);
        _imageRect = new Rect(_outlinePad, _outlinePad, size.Width, size.Height);
    }

    public override int Length { get; }
    public override Size Size { get; }
    public ImageStyle Style { get; }
    public double TotalHeight => Size.Height;
    public double TotalWidth => Size.Width;
    public override double Baseline => Size.Height;

    public override TextRunProperties Properties { get; }

    public override void Draw(DrawingContext drawingContext, Point origin)
    {
        drawingContext.DrawImage(_image, _imageRect.Translate(origin));
    }
}

public sealed class EmptyImageTextRun(TextRunProperties properties, int length = 1) : DrawableTextRun
{
    public override int Length { get; } = length;

    public override Size Size => default;

    public override double Baseline => 0;

    public override TextRunProperties Properties { get; } = properties;

    public override void Draw(DrawingContext drawingContext, Point origin)
    {
    }
}
#endregion CUSTOM_TEXT_RUNS
