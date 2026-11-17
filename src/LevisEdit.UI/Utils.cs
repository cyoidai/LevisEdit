namespace LevisEdit.UI;

public static class Utils
{
    public static Avalonia.Media.Color ToAvaloniaColor(System.Drawing.Color color)
        => new Avalonia.Media.Color(color.A, color.R, color.G, color.B);

    public static System.Drawing.Color ToDrawingColor(Avalonia.Media.Color color)
        => System.Drawing.Color.FromArgb(color.A, color.R, color.G, color.B);
}
