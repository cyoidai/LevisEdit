using System;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.Documents;
using Avalonia.Media;

namespace LevisEdit.UI.Controls;

public class ColorBarIcon : Control
{
    public static readonly StyledProperty<Geometry?> DataProperty
        = AvaloniaProperty.Register<ColorBarIcon, Geometry?>(nameof(Data));
    public static readonly StyledProperty<IBrush?> BarBrushProperty
        = AvaloniaProperty.Register<ColorBarIcon, IBrush?>(nameof(BarBrush));
    public static readonly StyledProperty<IBrush?> ForegroundProperty
        = TextElement.ForegroundProperty.AddOwner<ColorBarIcon>();

    private static readonly Rect s_viewport = new(2, 2, 20, 22);
    private static readonly RoundedRect s_bar = new(new Rect(2, 20, 20, 4), 2);
    private const double DefaultSize = 16;

    static ColorBarIcon()
    {
        AffectsRender<ColorBarIcon>(DataProperty, BarBrushProperty, ForegroundProperty);
    }

    public Geometry? Data
    {
        get => GetValue(DataProperty);
        set => SetValue(DataProperty, value);
    }

    public IBrush? BarBrush
    {
        get => GetValue(BarBrushProperty);
        set => SetValue(BarBrushProperty, value);
    }

    public IBrush? Foreground
    {
        get => GetValue(ForegroundProperty);
        set => SetValue(ForegroundProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
        => new(Math.Min(DefaultSize, availableSize.Width), Math.Min(DefaultSize, availableSize.Height));

    public override void Render(DrawingContext context)
    {
        Size size = Bounds.Size;
        double scale = Math.Min(size.Width / s_viewport.Width, size.Height / s_viewport.Height);
        if (scale <= 0)
            return;
        double offsetX = (size.Width - s_viewport.Width * scale) / 2 - s_viewport.X * scale;
        double offsetY = (size.Height - s_viewport.Height * scale) / 2 - s_viewport.Y * scale;

        using (context.PushTransform(Matrix.CreateScale(scale, scale) * Matrix.CreateTranslation(offsetX, offsetY)))
        {
            if (Data is not null)
                context.DrawGeometry(Foreground, null, Data);
            context.DrawRectangle(BarBrush ?? Foreground, null, s_bar);
        }
    }
}
