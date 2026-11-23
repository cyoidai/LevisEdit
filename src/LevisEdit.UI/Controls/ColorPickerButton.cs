using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace LevisEdit.UI.Controls;

public class ColorPickerButton : Button
{
    private const double SwatchSize = 24;
    private const double SwatchPadding = 4;

    public static readonly StyledProperty<Color?> ColorProperty
        = AvaloniaProperty.Register<ColorPickerButton, Color?>(
            nameof(Color), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<IBrush?> DefaultBrushProperty
        = AvaloniaProperty.Register<ColorPickerButton, IBrush?>(nameof(DefaultBrush));
    public static readonly StyledProperty<string> DefaultLabelProperty
        = AvaloniaProperty.Register<ColorPickerButton, string>(nameof(DefaultLabel), "Automatic");
    public static readonly StyledProperty<bool> ShowDefaultSwatchProperty
        = AvaloniaProperty.Register<ColorPickerButton, bool>(nameof(ShowDefaultSwatch));
    public static readonly StyledProperty<IColorPalette?> PaletteProperty
        = ColorPanel.PaletteProperty.AddOwner<ColorPickerButton>();

    public event EventHandler<Color?>? ColorPicked;

    private readonly Ellipse m_swatch;
    private readonly Button m_defaultButton;
    private readonly Border m_defaultSwatch;
    private IDisposable? m_defaultSwatchBinding;
    private IDisposable? m_swatchFillBinding;

    public ColorPickerButton()
    {
        m_swatch = new Ellipse
        {
            Width = SwatchSize,
            Height = SwatchSize,
            StrokeThickness = 1,
        };
        m_swatch.Bind(Shape.StrokeProperty, m_swatch.GetResourceObservable("SystemControlForegroundBaseMediumLowBrush"));
        Content = m_swatch;
        Padding = new Thickness(SwatchPadding);
        CornerRadius = new CornerRadius(SwatchSize / 2 + SwatchPadding);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);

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
        UpdateSwatch();
    }

    protected override Type StyleKeyOverride => typeof(Button);

    public Color? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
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
            UpdateSwatch();
        else if (change.Property == DefaultBrushProperty)
        {
            UpdateDefaultSwatch();
            UpdateSwatch();
        }
    }

    private void UpdateSwatch()
    {
        m_swatchFillBinding?.Dispose();
        m_swatchFillBinding = null;
        if (Color is { } color)
            m_swatch.Fill = new ImmutableSolidColorBrush(color);
        else if (DefaultBrush is { } brush)
            m_swatch.Fill = brush;
        else
            m_swatchFillBinding = m_swatch.Bind(Shape.FillProperty, this.GetObservable(ForegroundProperty));
    }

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
        ColorPicked?.Invoke(this, null);
    }

    private void OnPaletteColorSelected(object? sender, ColorSelectedEventArgs eventArgs)
    {
        SetCurrentValue(ColorProperty, eventArgs.Color);
        Flyout?.Hide();
        ColorPicked?.Invoke(this, eventArgs.Color);
    }
}
