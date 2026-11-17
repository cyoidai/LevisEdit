using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace LevisEdit.UI.Controls;

public class ColorPickerButton : Button
{
    public static readonly StyledProperty<Color?> ColorProperty
        = AvaloniaProperty.Register<ColorPickerButton, Color?>(
            nameof(Color), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<Geometry?> GlyphProperty
        = AvaloniaProperty.Register<ColorPickerButton, Geometry?>(nameof(Glyph));
    public static readonly StyledProperty<IBrush?> DefaultBrushProperty
        = AvaloniaProperty.Register<ColorPickerButton, IBrush?>(nameof(DefaultBrush));
    public static readonly StyledProperty<string> DefaultLabelProperty
        = AvaloniaProperty.Register<ColorPickerButton, string>(nameof(DefaultLabel), "Automatic");
    public static readonly StyledProperty<bool> ShowDefaultSwatchProperty
        = AvaloniaProperty.Register<ColorPickerButton, bool>(nameof(ShowDefaultSwatch));
    public static readonly StyledProperty<IColorPalette?> PaletteProperty
        = ColorPanel.PaletteProperty.AddOwner<ColorPickerButton>();

    private readonly ColorBarIcon m_icon = new();
    private readonly Button m_defaultButton;
    private readonly Border m_defaultSwatch;
    private IDisposable? m_defaultSwatchBinding;

    public ColorPickerButton()
    {
        m_icon[!ColorBarIcon.DataProperty] = this[!GlyphProperty];
        Content = m_icon;

        m_defaultSwatch = new Border
        {
            Width = 16,
            Height = 16,
            CornerRadius = new CornerRadius(2),
            [!IsVisibleProperty] = this[!ShowDefaultSwatchProperty],
        };
        var defaultLabel = new TextBlock
        {
            VerticalAlignment = VerticalAlignment.Center,
            [!TextBlock.TextProperty] = this[!DefaultLabelProperty],
        };
        m_defaultButton = new Button
        {
            HorizontalAlignment = HorizontalAlignment.Stretch,
            HorizontalContentAlignment = HorizontalAlignment.Left,
            Background = Brushes.Transparent,
            BorderThickness = new Thickness(0),
            Content = new StackPanel
            {
                Orientation = Orientation.Horizontal,
                Spacing = 8,
                Children = { m_defaultSwatch, defaultLabel },
            },
        };
        m_defaultButton.Click += OnDefaultClick;

        var colorPanel = new ColorPanel { [!ColorPanel.PaletteProperty] = this[!PaletteProperty] };
        colorPanel.ColorSelected += OnPaletteColorSelected;

        Flyout = new Flyout
        {
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            Content = new StackPanel
            {
                Children = { m_defaultButton, new Separator(), colorPanel },
            },
        };

        UpdateDefaultSwatch();
        UpdateBar();
    }

    protected override Type StyleKeyOverride => typeof(Button);

    public Color? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    public Geometry? Glyph
    {
        get => GetValue(GlyphProperty);
        set => SetValue(GlyphProperty, value);
    }

    public IBrush? DefaultBrush
    {
        get => GetValue(DefaultBrushProperty);
        set => SetValue(DefaultBrushProperty, value);
    }

    public string DefaultLabel
    {
        get => GetValue(DefaultLabelProperty);
        set => SetValue(DefaultLabelProperty, value);
    }

    public bool ShowDefaultSwatch
    {
        get => GetValue(ShowDefaultSwatchProperty);
        set => SetValue(ShowDefaultSwatchProperty, value);
    }

    public IColorPalette? Palette
    {
        get => GetValue(PaletteProperty);
        set => SetValue(PaletteProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorProperty)
            UpdateBar();
        else if (change.Property == DefaultBrushProperty)
        {
            UpdateDefaultSwatch();
            UpdateBar();
        }
    }

    private void UpdateBar()
        => m_icon.BarBrush = Color is { } color ? new ImmutableSolidColorBrush(color) : DefaultBrush;

    private void UpdateDefaultSwatch()
    {
        m_defaultSwatchBinding?.Dispose();
        m_defaultSwatchBinding = null;
        if (DefaultBrush is { } brush)
            m_defaultSwatch.Background = brush;
        else
            m_defaultSwatchBinding = m_defaultSwatch.Bind(
                Border.BackgroundProperty, m_defaultButton.GetObservable(ForegroundProperty));
    }

    private void OnDefaultClick(object? sender, RoutedEventArgs eventArgs)
    {
        SetCurrentValue(ColorProperty, null);
        Flyout?.Hide();
    }

    private void OnPaletteColorSelected(object? sender, ColorSelectedEventArgs eventArgs)
    {
        SetCurrentValue(ColorProperty, eventArgs.Color);
        Flyout?.Hide();
    }
}
