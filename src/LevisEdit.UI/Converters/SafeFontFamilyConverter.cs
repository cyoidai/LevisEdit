using System.Globalization;
using Avalonia.Data.Converters;
using Avalonia.Media;

namespace LevisEdit.UI.Converters;

public class SafeFontFamilyConverter : IValueConverter
{
    public object Convert(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        try
        {
            if (value is string fontName && !string.IsNullOrWhiteSpace(fontName))
                return new FontFamily(fontName);
            if (value is FontFamily fontFamily && !string.IsNullOrWhiteSpace(fontFamily.Name))
                return fontFamily;
        }
        catch
        {}
        return FontFamily.Default;
    }

    public object ConvertBack(object? value, Type targetType, object? parameter, CultureInfo culture)
    {
        throw new NotSupportedException();
    }
}
