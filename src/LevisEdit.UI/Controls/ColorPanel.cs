using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Media.Immutable;

namespace LevisEdit.UI.Controls;

public class ColorSelectedEventArgs(RoutedEvent routedEvent, Color color) : RoutedEventArgs(routedEvent)
{
    public Color Color { get; } = color;
}

public class ColorPanel : Control
{
    public static readonly StyledProperty<IColorPalette?> PaletteProperty
        = AvaloniaProperty.Register<ColorPanel, IColorPalette?>(
            nameof(Palette), new MaterialHalfColorPalette());
    public static readonly StyledProperty<double> SwatchSizeProperty
        = AvaloniaProperty.Register<ColorPanel, double>(nameof(SwatchSize), 24);
    public static readonly StyledProperty<CornerRadius> CornerRadiusProperty
        = AvaloniaProperty.Register<ColorPanel, CornerRadius>(nameof(CornerRadius), new CornerRadius(4));

    public static readonly RoutedEvent<ColorSelectedEventArgs> ColorSelectedEvent
        = RoutedEvent.Register<ColorPanel, ColorSelectedEventArgs>(
            nameof(ColorSelected), RoutingStrategies.Bubble);

    private static readonly IPen s_hoverOuterPen = new ImmutablePen(Brushes.Black, 1);
    private static readonly IPen s_hoverInnerPen = new ImmutablePen(Brushes.White, 2);

    private IBrush[,]? m_brushes;
    private (int Color, int Shade)? m_hovered;
    private (int Color, int Shade)? m_pressed;

    static ColorPanel()
    {
        AffectsMeasure<ColorPanel>(PaletteProperty, SwatchSizeProperty);
        AffectsRender<ColorPanel>(PaletteProperty, SwatchSizeProperty, CornerRadiusProperty);
        CursorProperty.OverrideDefaultValue<ColorPanel>(new Cursor(StandardCursorType.Hand));
    }

    public IColorPalette? Palette
    {
        get => GetValue(PaletteProperty);
        set => SetValue(PaletteProperty, value);
    }

    public double SwatchSize
    {
        get => GetValue(SwatchSizeProperty);
        set => SetValue(SwatchSizeProperty, value);
    }

    public CornerRadius CornerRadius
    {
        get => GetValue(CornerRadiusProperty);
        set => SetValue(CornerRadiusProperty, value);
    }

    public event EventHandler<ColorSelectedEventArgs>? ColorSelected
    {
        add => AddHandler(ColorSelectedEvent, value);
        remove => RemoveHandler(ColorSelectedEvent, value);
    }

    protected override Size MeasureOverride(Size availableSize)
        => Palette is { } palette
            ? new Size(palette.ColorCount * SwatchSize, palette.ShadeCount * SwatchSize)
            : default;

    public override void Render(DrawingContext context)
    {
        if (Palette is not { } palette)
            return;

        m_brushes ??= CreateBrushes(palette);
        using (context.PushClip(new RoundedRect(new Rect(Bounds.Size), CornerRadius)))
        {
            for (int color = 0; color < palette.ColorCount; color++)
                for (int shade = 0; shade < palette.ShadeCount; shade++)
                    context.FillRectangle(m_brushes[color, shade], SwatchRect(color, shade));
        }

        if (m_hovered is var (hoveredColor, hoveredShade))
        {
            Rect rect = SwatchRect(hoveredColor, hoveredShade);
            context.DrawRectangle(null, s_hoverOuterPen, rect.Deflate(0.5));
            context.DrawRectangle(null, s_hoverInnerPen, rect.Deflate(2));
        }
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == PaletteProperty)
            m_brushes = null;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        m_hovered = null;
        m_pressed = null;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        SetHovered(HitTestSwatch(e.GetPosition(this)));
    }

    protected override void OnPointerExited(PointerEventArgs e)
    {
        base.OnPointerExited(e);
        SetHovered(null);
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        if (!e.GetCurrentPoint(this).Properties.IsLeftButtonPressed)
            return;
        m_pressed = HitTestSwatch(e.GetPosition(this));
        e.Handled = m_pressed is not null;
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        var released = HitTestSwatch(e.GetPosition(this));
        bool isClick = released is not null && released == m_pressed;
        m_pressed = null;
        if (isClick && Palette is { } palette && released is var (color, shade))
        {
            e.Handled = true;
            RaiseEvent(new ColorSelectedEventArgs(ColorSelectedEvent, palette.GetColor(color, shade)));
        }
    }

    private static IBrush[,] CreateBrushes(IColorPalette palette)
    {
        var brushes = new IBrush[palette.ColorCount, palette.ShadeCount];
        for (int color = 0; color < palette.ColorCount; color++)
            for (int shade = 0; shade < palette.ShadeCount; shade++)
                brushes[color, shade] = new ImmutableSolidColorBrush(palette.GetColor(color, shade));
        return brushes;
    }

    private Rect SwatchRect(int color, int shade)
        => new(color * SwatchSize, shade * SwatchSize, SwatchSize, SwatchSize);

    private (int Color, int Shade)? HitTestSwatch(Point point)
    {
        if (Palette is not { } palette || SwatchSize <= 0)
            return null;
        int color = (int)Math.Floor(point.X / SwatchSize);
        int shade = (int)Math.Floor(point.Y / SwatchSize);
        if (color < 0 || color >= palette.ColorCount || shade < 0 || shade >= palette.ShadeCount)
            return null;
        return (color, shade);
    }

    private void SetHovered((int Color, int Shade)? swatch)
    {
        if (swatch == m_hovered)
            return;
        m_hovered = swatch;
        InvalidateVisual();
    }
}
