using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LevisEdit.Document;

namespace LevisEdit.UI;

public class DocumentRenderer
{
    private static readonly TextStyle s_defaultStyle = new("default");

    public static IBrush ToAvaloniaBrush(System.Drawing.Color color)
        => new SolidColorBrush(Color.FromArgb(color.A, color.R, color.G, color.B));

    public static TextBlock RenderText(string text, TextStyle style)
    {
        TextBlock control = new()
        {
            Text = text,
            FontSize = style.FontSize,
            FontFamily = FontFamily.Parse(style.FontFamily),
            FontWeight = style.IsBold
                ? FontWeight.Bold
                : FontWeight.Normal,
            FontStyle = style.IsItalic
                ? FontStyle.Italic
                : FontStyle.Normal,
            TextWrapping = TextWrapping.Wrap,
            Margin = new Thickness(left: 0, top: style.SpaceAbove, right: 0, bottom: style.SpaceBelow)
        };
        if (!style.TextColor.IsEmpty)
            control.Foreground = ToAvaloniaBrush(style.TextColor);
        if (!style.HighlightColor.IsEmpty)
            control.Background = ToAvaloniaBrush(style.HighlightColor);
        return control;
    }

    public static Control RenderDocument(LevisDocument document)
    {
        Border pageBorder = new()
        {
            BoxShadow = BoxShadows.Parse("5 5 10 0 #4c4c4c72"),
            Margin = Thickness.Parse("8"),
            Padding = Thickness.Parse("8")
        };
        StackPanel page = new()
        {
            Background = Brushes.White
        };
        foreach (IWord word in document.Words)
        {
            if (word is TextWord textWord)
            {
                TextStyle style = textWord.Style ?? s_defaultStyle;
                foreach (string paragraph in textWord.Text.Split("\r\n"))
                {
                    TextBlock textBlock = RenderText(paragraph, style);
                    page.Children.Add(textBlock);
                }
            }
            else
                throw new NotSupportedException($"Unsupported type: {word.GetType().Name}");
        }
        pageBorder.Child = page;
        return pageBorder;
    }
}
