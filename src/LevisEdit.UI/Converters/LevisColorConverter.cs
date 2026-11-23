using System;
using System.Globalization;
using Avalonia.Data;
using Avalonia.Data.Converters;
using LevisEdit.Document;

namespace LevisEdit.UI.Converters;

public class LevisColorConverter : IValueConverter
{
    public static readonly LevisColorConverter Instance = new();

    public object? Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        if (value is not LevisColor color || color.IsEmpty)
            return null;
        return Utils.ToAvaloniaColor(color.Color);
    }

    public object? ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
        => BindingOperations.DoNothing;
}
