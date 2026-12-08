using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class ImageStyleEdit : UserControl
{
    public ImageStyleEdit()
    {
        InitializeComponent();
        m_outlineColor.ColorPicked += OnOutlineColorPicked;
        m_outlineColorInvert.Click += OnOutlineColorInvertClick;
    }

    public static readonly StyledProperty<ImageStyle> ImageStyleProperty
        = AvaloniaProperty.Register<ImageStyleEdit, ImageStyle>(
            nameof(ImageStyle), coerce: CoerceImageStyle);

    public ImageStyle ImageStyle
    {
        get => GetValue(ImageStyleProperty);
        set => SetValue(ImageStyleProperty, value);
    }

    private static ImageStyle CoerceImageStyle(AvaloniaObject sender, ImageStyle? imageStyle)
        => imageStyle ?? new ImageStyle();

    private void OnOutlineColorPicked(object? sender, Avalonia.Media.Color? color)
    {
        bool invert = !ImageStyle.OutlineColor.IsEmpty && (m_outlineColorInvert.IsChecked ?? false);
        ImageStyle.OutlineColor = color is { } picked
            ? new LevisColor(Utils.ToDrawingColor(picked), invert)
            : LevisColor.Empty;
    }

    private void OnOutlineColorInvertClick(object? sender, RoutedEventArgs eventArgs)
    {
        ImageStyle.OutlineColor = new LevisColor(ImageStyle.OutlineColor.Color, m_outlineColorInvert.IsChecked ?? false);
    }
}