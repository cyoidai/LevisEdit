namespace LevisEdit.UI;

public static class Utils
{
    public static Avalonia.Media.Color ToAvaloniaColor(System.Drawing.Color color)
        => new Avalonia.Media.Color(color.A, color.R, color.G, color.B);
}
