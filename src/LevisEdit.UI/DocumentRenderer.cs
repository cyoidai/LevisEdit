using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;
using LevisEdit.Document;

namespace LevisEdit.UI;

public class DocumentRenderer
{
    public static IBrush ToAvaloniaBrush(System.Drawing.Color color)
        => new SolidColorBrush(Utils.ToAvaloniaColor(color));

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
        SetColors();
        control.ActualThemeVariantChanged += (_, _) => SetColors();
        return control;

        void SetColors()
        {
            control.Foreground = ToAvaloniaBrush(Utils.ToDrawingColor(style.TextColor, control.ActualThemeVariant));
            control.Background = ToAvaloniaBrush(Utils.ToDrawingColor(style.HighlightColor, control.ActualThemeVariant));
        }
    }
}
