using Avalonia.Controls;
using Avalonia.Media;
using LevisEdit.Document;

namespace LevisEdit.UI;

public class DocumentRenderer
{
    public static TextBlock RenderText(string text, TextStyle style)
    {
        return new TextBlock()
        {
            Text = text,
            FontSize = style.FontSize,
            FontWeight = style.IsBold
                ? FontWeight.Bold
                : FontWeight.Normal,
            FontStyle = style.IsItalic
                ? FontStyle.Italic
                : FontStyle.Normal
        };
    }
}
