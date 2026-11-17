using LevisEdit.Document;

namespace LevisEdit.UI;

public static class Utils
{
    public static Avalonia.Media.Color ToAvaloniaColor(System.Drawing.Color color)
        => new Avalonia.Media.Color(color.A, color.R, color.G, color.B);

    public static System.Drawing.Color ToDrawingColor(Avalonia.Media.Color color)
        => System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);

    public static Avalonia.Media.TextAlignment ToAvaloniaTextAlignment(TextAlignment alignment)
    {
        switch (alignment)
        {
            case TextAlignment.Left:
                return Avalonia.Media.TextAlignment.Left;
            case TextAlignment.Center:
                return Avalonia.Media.TextAlignment.Center;
            case TextAlignment.Justify:
                return Avalonia.Media.TextAlignment.Justify;
            case TextAlignment.Right:
                return Avalonia.Media.TextAlignment.Right;
            default:
                return Avalonia.Media.TextAlignment.Left;
        }
    }
}
