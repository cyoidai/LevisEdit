using Avalonia.Styling;
using LevisEdit.Document;

namespace LevisEdit.UI;

public static class Utils
{
    public static Avalonia.Media.Color ToAvaloniaColor(System.Drawing.Color color)
        => new Avalonia.Media.Color(color.A, color.R, color.G, color.B);

    public static System.Drawing.Color ToDrawingColor(Avalonia.Media.Color? color)
    {
        if (color is null)
            return System.Drawing.Color.Empty;
        return System.Drawing.Color.FromArgb(color.Value.A, color.Value.R, color.Value.G, color.Value.B);
    }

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

    public static System.Drawing.Color InvertColor(System.Drawing.Color color)
    {
        return System.Drawing.Color.FromArgb(color.ToArgb() ^ 0xFFFFFF);
    }

    public static Avalonia.Media.Color InvertColor(Avalonia.Media.Color color)
    {
        return Avalonia.Media.Color.FromArgb(
            color.A,
            (byte) (255 - color.R),
            (byte) (255 - color.G),
            (byte) (255 - color.B)
        );
    }

    public static Avalonia.Media.Color ToAvaloniaColor(LevisColor color, ThemeVariant themeVariant)
    {
        if (color.InvertWhenDark && themeVariant == ThemeVariant.Dark)
        {
            return ToAvaloniaColor(InvertColor(color.Color));
        }
        return ToAvaloniaColor(color.Color);
    }

    public static System.Drawing.Color ToDrawingColor(LevisColor color, ThemeVariant themeVariant)
    {
        if (color.InvertWhenDark && themeVariant == ThemeVariant.Dark)
        {
            return InvertColor(color.Color);
        }
        return color.Color;
    }
}
