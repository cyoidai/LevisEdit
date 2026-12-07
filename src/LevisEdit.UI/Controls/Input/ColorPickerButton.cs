using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Converters;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Shapes;
using Avalonia.Data;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Layout;
using Avalonia.Media;
using Avalonia.Media.Immutable;
using LevisEdit.UI.Controls.Dialogs;

namespace LevisEdit.UI.Controls.Input;

/// <summary>
/// A round button that shows a color. Clicking it opens a flyout with three tabs:
/// Palette (preset colors plus a default option such as "Automatic"),
/// Wheel (a color wheel with a brightness slider) and
/// Custom (Red, Green, Blue, Alpha and hex inputs).
/// Palette picks apply right away; Wheel and Custom apply when Apply is clicked.
/// </summary>
public class ColorPickerButton : Button
{
    private const double SwatchSize = 24;
    private const double SwatchPadding = 4;
    private const double WheelSize = 200;
    // Where alpha goes in an 8-digit hex: Trailing is RRGGBBAA, Leading is AARRGGBB.
    private const AlphaComponentPosition HexAlphaPosition = AlphaComponentPosition.Trailing;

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

    /// <summary>
    /// Raised when the user picks a color. The value is null when they pick the
    /// default option. Not raised when Color is set from code.
    /// </summary>
    public event EventHandler<Color?>? ColorPicked;

    // The circle on the button itself.
    private readonly Ellipse m_swatch;
    private readonly Button m_defaultButton;
    // The small square next to the default option.
    private readonly Border m_defaultSwatch;
    private readonly ColorSpectrum m_wheel;
    private readonly NumericUpDown m_red;
    private readonly NumericUpDown m_green;
    private readonly NumericUpDown m_blue;
    private readonly NumericUpDown m_alpha;
    private readonly TextBox m_hex;
    // The preview circle under the Wheel and Custom tabs.
    private readonly Ellipse m_draftSwatch;
    private IDisposable? m_defaultSwatchBinding;
    private IDisposable? m_swatchFillBinding;
    private IDisposable? m_draftSwatchFillBinding;
    // The color being built on the Wheel and Custom tabs; null stands for the default (Automatic/None).
    private Color? m_draftColor;
    // True while SetDraftColor fills in the inputs, so their change events don't feed back in.
    private bool m_isSyncingDraft;
    // True while a warning dialog is open, so the flyout keeps the user's entries when it reopens.
    private bool m_isShowingWarning;

    public ColorPickerButton()
    {
        m_swatch = CreateSwatch();
        Content = m_swatch;
        Padding = new Thickness(SwatchPadding);
        CornerRadius = new CornerRadius(SwatchSize / 2 + SwatchPadding);
        Background = Brushes.Transparent;
        BorderThickness = new Thickness(0);

        // Palette tab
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

        // Wheel tab
        m_wheel = new ColorSpectrum
        {
            Shape = ColorSpectrumShape.Ring,
            Components = ColorSpectrumComponents.HueSaturation,
            Width = WheelSize,
            Height = WheelSize,
        };
        m_wheel.ColorChanged += OnWheelColorChanged;
        var brightnessSlider = new ColorSlider
        {
            ColorModel = ColorModel.Hsva,
            ColorComponent = ColorComponent.Component3,
            // Show the selected color's real brightness range rather than a fully saturated one.
            IsPerceptive = false,
            [!!ColorSlider.HsvColorProperty] = m_wheel[!!ColorSpectrum.HsvColorProperty],
        };
        ToolTip.SetTip(brightnessSlider, "Brightness");

        // Custom tab
        m_red = CreateComponentInput(0);
        m_green = CreateComponentInput(1);
        m_blue = CreateComponentInput(2);
        m_alpha = CreateComponentInput(3);
        m_hex = new TextBox
        {
            PlaceholderText = "RRGGBBAA",
            [Grid.RowProperty] = 4,
            [Grid.ColumnProperty] = 1,
        };
        m_hex.KeyDown += OnHexKeyDown;
        var testHexButton = new Button
        {
            Content = "Test",
            [Grid.RowProperty] = 4,
            [Grid.ColumnProperty] = 2,
        };
        ToolTip.SetTip(testHexButton, "Preview this hex color");
        testHexButton.Click += OnTestHexClick;

        // Preview and Apply, shared by the Wheel and Custom tabs
        m_draftSwatch = CreateSwatch();
        var applyButton = new Button { Content = "Apply", HorizontalAlignment = HorizontalAlignment.Right };
        applyButton.Click += OnApplyClick;
        var draftFooter = new DockPanel
        {
            IsVisible = false,
            Children = { m_draftSwatch, applyButton },
        };

        var paletteTab = CreateTab("Palette", new StackPanel
        {
            Children = { m_defaultButton, new Separator(), colorPanel },
        });
        var tabs = new TabControl
        {
            Items =
            {
                paletteTab,
                CreateTab("Wheel", new StackPanel
                {
                    Spacing = 8,
                    Children = { m_wheel, brightnessSlider },
                }),
                CreateTab("Custom", new Grid
                {
                    ColumnDefinitions = new ColumnDefinitions("Auto,*,Auto"),
                    RowDefinitions = new RowDefinitions("Auto,Auto,Auto,Auto,Auto"),
                    ColumnSpacing = 8,
                    RowSpacing = 8,
                    Children =
                    {
                        CreateLabel("Red", 0), m_red,
                        CreateLabel("Green", 1), m_green,
                        CreateLabel("Blue", 2), m_blue,
                        CreateLabel("Alpha", 3), m_alpha,
                        CreateLabel("Hex", 4), m_hex, testHexButton,
                    },
                }),
            },
        };
        tabs.SelectionChanged += (_, _) => draftFooter.IsVisible = tabs.SelectedItem != paletteTab;
        // Line the footer up with the tab content, which the TabControl pads.
        draftFooter.Bind(MarginProperty, tabs.GetObservable(PaddingProperty));

        var flyout = new Flyout
        {
            Placement = PlacementMode.BottomEdgeAlignedLeft,
            Content = new StackPanel
            {
                Spacing = 8,
                Children = { tabs, draftFooter },
            },
        };
        flyout.Opening += OnFlyoutOpening;
        Flyout = flyout;

        UpdateDefaultSwatch();
        UpdateSwatch();
        SetDraftColor(Color);
    }

    protected override Type StyleKeyOverride => typeof(Button);

    /// <summary>The picked color, or null for the default option.</summary>
    public Color? Color
    {
        get => GetValue(ColorProperty);
        set => SetValue(ColorProperty, value);
    }

    /// <summary>
    /// What the circle and the default option's square show when Color is null.
    /// If this is null too, the button's text color is used.
    /// </summary>
    public IBrush? DefaultBrush
    {
        get => GetValue(DefaultBrushProperty);
        set => SetValue(DefaultBrushProperty, value);
    }

    /// <summary>Text of the default option, such as "Automatic" or "None".</summary>
    public string DefaultLabel
    {
        get => GetValue(DefaultLabelProperty);
        set => SetValue(DefaultLabelProperty, value);
    }

    /// <summary>Whether a small color square is shown next to the default option.</summary>
    public bool ShowDefaultSwatch
    {
        get => GetValue(ShowDefaultSwatchProperty);
        set => SetValue(ShowDefaultSwatchProperty, value);
    }

    /// <summary>The preset colors on the Palette tab.</summary>
    public IColorPalette? Palette
    {
        get => GetValue(PaletteProperty);
        set => SetValue(PaletteProperty, value);
    }

    /// <summary>Redraws the circles and the default option's square when Color or DefaultBrush changes.</summary>
    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == ColorProperty)
            UpdateSwatch();
        else if (change.Property == DefaultBrushProperty)
        {
            UpdateDefaultSwatch();
            UpdateSwatch();
            UpdateDraftSwatch();
        }
    }

    /// <summary>Makes an outlined circle for showing a color.</summary>
    private static Ellipse CreateSwatch()
    {
        var swatch = new Ellipse
        {
            Width = SwatchSize,
            Height = SwatchSize,
            StrokeThickness = 1,
        };
        swatch.Bind(Shape.StrokeProperty, swatch.GetResourceObservable("SystemControlForegroundBaseMediumLowBrush"));
        return swatch;
    }

    /// <summary>Makes a tab for the flyout.</summary>
    private static TabItem CreateTab(string header, Control content)
        => new()
        {
            Header = header,
            Content = content,
            // Fluent sizes tab headers for page navigation; shrink them to suit a flyout.
            FontSize = 16,
            MinHeight = 36,
        };

    /// <summary>Makes a row label for the Custom tab.</summary>
    private static TextBlock CreateLabel(string text, int row)
        => new()
        {
            Text = text,
            VerticalAlignment = VerticalAlignment.Center,
            [Grid.RowProperty] = row,
        };

    /// <summary>Makes a whole-number box for one color channel on the Custom tab.</summary>
    private NumericUpDown CreateComponentInput(int row)
    {
        // No Minimum/Maximum: out-of-range values are caught in OnComponentValueChanged
        // so the user gets a warning instead of a silent clamp.
        var input = new NumericUpDown
        {
            Increment = 1,
            FormatString = "0",
            ParsingNumberStyle = NumberStyles.Integer,
            [Grid.RowProperty] = row,
            [Grid.ColumnProperty] = 1,
            [Grid.ColumnSpanProperty] = 2,
        };
        input.ValueChanged += OnComponentValueChanged;
        return input;
    }

    /// <summary>Shows Color in the button's circle.</summary>
    private void UpdateSwatch()
        => FillSwatch(m_swatch, Color, ref m_swatchFillBinding);

    /// <summary>Shows the draft color in the preview circle.</summary>
    private void UpdateDraftSwatch()
        => FillSwatch(m_draftSwatch, m_draftColor, ref m_draftSwatchFillBinding);

    /// <summary>
    /// Fills a circle with a color. With no color it uses DefaultBrush, or the
    /// button's text color if that is not set. <paramref name="fillBinding"/> holds
    /// the link to the text color so the next call can remove it.
    /// </summary>
    private void FillSwatch(Shape swatch, Color? color, ref IDisposable? fillBinding)
    {
        fillBinding?.Dispose();
        fillBinding = null;
        if (color is { } solid)
            swatch.Fill = new ImmutableSolidColorBrush(solid);
        else if (DefaultBrush is { } brush)
            swatch.Fill = brush;
        else
            fillBinding = swatch.Bind(Shape.FillProperty, this.GetObservable(ForegroundProperty));
    }

    /// <summary>Colors the small square next to the default option.</summary>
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

    /// <summary>
    /// Sets the draft color and shows it in the preview and every input, except
    /// <paramref name="source"/>, the one the user is changing.
    /// </summary>
    private void SetDraftColor(Color? color, Control? source = null)
    {
        m_draftColor = color;
        m_isSyncingDraft = true;
        try
        {
            if (source != m_red)
                m_red.Value = color?.R;
            if (source != m_green)
                m_green.Value = color?.G;
            if (source != m_blue)
                m_blue.Value = color?.B;
            if (source != m_alpha)
                m_alpha.Value = color?.A ?? 255;
            m_hex.Text = FormatHex(color);
            if (source != m_wheel && color is { } wheelColor)
                m_wheel.Color = wheelColor;
        }
        finally
        {
            m_isSyncingDraft = false;
        }
        UpdateDraftSwatch();
    }

    /// <summary>
    /// Reads the color from the Red, Green, Blue and Alpha inputs. When Red,
    /// Green and Blue are all empty there is no color; otherwise an empty input
    /// counts as 0, or as 255 for Alpha.
    /// </summary>
    private Color? ComponentsToColor()
    {
        if (m_red.Value is null && m_green.Value is null && m_blue.Value is null)
            return null;
        return new Color(
            ToComponent(m_alpha.Value, 255),
            ToComponent(m_red.Value, 0),
            ToComponent(m_green.Value, 0),
            ToComponent(m_blue.Value, 0));
    }

    /// <summary>Turns a number box value into a 0-255 channel, or <paramref name="fallback"/> if the box is empty.</summary>
    private static byte ToComponent(decimal? value, byte fallback)
        => value is { } component ? (byte)Math.Clamp(component, 0, 255) : fallback;

    /// <summary>Turns a color into hex text: 6 digits, or 8 if it is partly transparent. Empty for no color.</summary>
    private static string FormatHex(Color? color)
        => color is { } solid
            ? ColorToHexConverter.ToHexString(solid, HexAlphaPosition, includeAlpha: solid.A != 255, includeSymbol: false)
            : string.Empty;

    /// <summary>
    /// Parses RRGGBB or RRGGBBAA, with or without a leading '#'. Returns null
    /// for anything else.
    /// </summary>
    private static Color? ParseHex(string? text)
    {
        string hex = text?.Trim() ?? string.Empty;
        if (hex.StartsWith('#'))
            hex = hex[1..];
        if (hex.Length is not (6 or 8) || !hex.All(char.IsAsciiHexDigit))
            return null;
        return ColorToHexConverter.ParseHexString("#" + hex, HexAlphaPosition);
    }

    /// <summary>
    /// Shows a warning dialog over the window. The flyout closes when the
    /// dialog takes focus, so it is reopened afterwards with its draft intact.
    /// </summary>
    private async Task ShowWarning(string message)
    {
        if (TopLevel.GetTopLevel(this) is not Window owner)
            return;
        bool wasOpen = Flyout?.IsOpen ?? false;
        m_isShowingWarning = true;
        try
        {
            await MessageDialog.Warning(message).ShowDialog(owner);
            if (wasOpen && Flyout is { IsOpen: false } flyout)
                flyout.ShowAt(this);
        }
        finally
        {
            m_isShowingWarning = false;
        }
    }

    /// <summary>Sets Color, closes the flyout and raises ColorPicked.</summary>
    private void PickColor(Color? color)
    {
        SetCurrentValue(ColorProperty, color);
        Flyout?.Hide();
        ColorPicked?.Invoke(this, color);
    }

    private void OnFlyoutOpening(object? sender, EventArgs eventArgs)
    {
        // Start from the current color, unless reopening after a warning.
        if (!m_isShowingWarning)
            SetDraftColor(Color);
    }

    private void OnDefaultClick(object? sender, RoutedEventArgs eventArgs)
        => PickColor(null);

    private void OnPaletteColorSelected(object? sender, ColorSelectedEventArgs eventArgs)
        => PickColor(eventArgs.Color);

    /// <summary>Makes the wheel's color the draft when the user moves the wheel or slider.</summary>
    private void OnWheelColorChanged(object? sender, ColorChangedEventArgs eventArgs)
    {
        if (!m_isSyncingDraft)
            SetDraftColor(eventArgs.NewColor, m_wheel);
    }

    /// <summary>Updates the draft when the user changes a number box, or warns if it is outside 0-255.</summary>
    private void OnComponentValueChanged(object? sender, NumericUpDownValueChangedEventArgs eventArgs)
    {
        if (m_isSyncingDraft || sender is not NumericUpDown input)
            return;
        if (eventArgs.NewValue is < 0 or > 255)
            _ = RejectComponentValue(input, eventArgs.OldValue);
        else
            SetDraftColor(ComponentsToColor(), input);
    }

    /// <summary>Warns, then puts back the value the box had before the bad entry.</summary>
    private async Task RejectComponentValue(NumericUpDown input, decimal? lastValidValue)
    {
        await ShowWarning("RGBA values must be between 0 and 255.");
        input.Value = lastValidValue;
    }

    /// <summary>Enter in the hex box works like the Test button.</summary>
    private void OnHexKeyDown(object? sender, KeyEventArgs eventArgs)
    {
        if (eventArgs.Key != Key.Enter)
            return;
        eventArgs.Handled = true;
        _ = CommitHex();
    }

    private void OnTestHexClick(object? sender, RoutedEventArgs eventArgs)
        => _ = CommitHex();

    /// <summary>
    /// Makes the typed hex the draft color, or warns and puts back the last
    /// valid hex. Returns whether the hex was valid.
    /// </summary>
    private async Task<bool> CommitHex()
    {
        if (ParseHex(m_hex.Text) is { } color)
        {
            SetDraftColor(color);
            return true;
        }
        await ShowWarning("Invalid hex. Enter 6 (RRGGBB) or 8 (RRGGBBAA) hex digits.");
        m_hex.Text = FormatHex(m_draftColor);
        return false;
    }

    private void OnApplyClick(object? sender, RoutedEventArgs eventArgs)
        => _ = ApplyDraft();

    /// <summary>
    /// Applies the draft color. A hex that was typed but not tested is checked
    /// first, so it isn't silently ignored.
    /// </summary>
    private async Task ApplyDraft()
    {
        if ((m_hex.Text ?? string.Empty) != FormatHex(m_draftColor) && !await CommitHex())
            return;
        PickColor(m_draftColor);
    }
}
