using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Media;

namespace LevisEdit.UI.Controls;

public class LeadingPriorityPanel : Panel
{
    protected override Size MeasureOverride(Size availableSize)
    {
        if (Children.Count == 0)
            return default;

        Size trailing = default;
        foreach (Control child in Children.Skip(1))
        {
            child.Measure(availableSize.WithWidth(double.PositiveInfinity));
            trailing = new Size(
                Math.Max(trailing.Width, child.DesiredSize.Width),
                Math.Max(trailing.Height, child.DesiredSize.Height));
        }

        Control leading = Children[0];
        double leadingMinWidth = leading.MinWidth + leading.Margin.Left + leading.Margin.Right;
        leading.Measure(availableSize.WithWidth(Math.Max(availableSize.Width - trailing.Width, leadingMinWidth)));

        return new Size(
            leading.DesiredSize.Width + trailing.Width,
            Math.Max(leading.DesiredSize.Height, trailing.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        if (Children.Count == 0)
            return finalSize;

        Control leading = Children[0];
        double leadingWidth = leading.DesiredSize.Width;
        leading.Arrange(new Rect(0, 0, leadingWidth, finalSize.Height));

        double remainingWidth = Math.Max(0, finalSize.Width - leadingWidth);
        foreach (Control child in Children.Skip(1))
        {
            child.Arrange(new Rect(leadingWidth, 0, Math.Max(remainingWidth, child.DesiredSize.Width), finalSize.Height));
            double visibleWidth = Math.Max(0, finalSize.Width - child.Bounds.X);
            child.Clip = child.Bounds.Width > visibleWidth
                ? new RectangleGeometry(new Rect(0, 0, visibleWidth, child.Bounds.Height))
                : null;
        }
        return finalSize;
    }
}
