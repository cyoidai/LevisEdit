using System;
using System.Globalization;
using Avalonia.Data.Converters;

namespace LevisEdit.UI.Converters;

public class DrawingColorConverter : IValueConverter
{
    public static readonly DrawingColorConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is System.Drawing.Color { IsEmpty: false } color ? Utils.ToAvaloniaColor(color) : null;

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => value is Avalonia.Media.Color color ? Utils.ToDrawingColor(color) : System.Drawing.Color.Empty;
}
