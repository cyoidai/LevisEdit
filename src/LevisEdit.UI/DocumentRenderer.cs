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
        UpdateForeground();
        control.ActualThemeVariantChanged += (_, _) => UpdateForeground();
        if (!style.HighlightColor.IsEmpty)
            control.Background = ToAvaloniaBrush(style.HighlightColor);
        return control;
        
        void UpdateForeground()
        {
            control.Foreground = ToAvaloniaBrush(
                Utils.GetCorrectDrawingColor(style.TextColor, control.ActualThemeVariant));
        }
    }
}
