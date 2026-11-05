using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;

namespace LevisEdit.UI.Controls;

public partial class FontPicker : UserControl
{
    public FontPicker()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<ObservableCollection<string>> SelectedFontsProperty
        = AvaloniaProperty.Register<FontPicker, ObservableCollection<string>>(
            nameof(SelectedFonts), coerce: CoerceSelectedFonts);

    private static ObservableCollection<string> CoerceSelectedFonts(AvaloniaObject sender, ObservableCollection<string> selectedFonts)
        => selectedFonts ?? new ObservableCollection<string>();

    public ObservableCollection<string> SelectedFonts
    {
        get => GetValue(SelectedFontsProperty);
        set => SetValue(SelectedFontsProperty, value);
    }
}
