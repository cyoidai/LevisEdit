using System;
using Avalonia;
using Avalonia.Controls;

namespace LevisEdit.UI.Controls;

public class OverflowHidingPanel : Panel
{
    public OverflowHidingPanel()
    {
        ClipToBounds = true;
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double width = 0;
        double height = 0;
        bool full = false;
        foreach (Control child in Children)
        {
            child.Measure(new Size(double.PositiveInfinity, availableSize.Height));
            height = Math.Max(height, child.DesiredSize.Height);
            if (full || width + child.DesiredSize.Width > availableSize.Width)
            {
                full = true;
                continue;
            }
            width += child.DesiredSize.Width;
        }
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double x = 0;
        bool full = false;
        foreach (Control child in Children) 
        {
            double childWidth = child.DesiredSize.Width;
            if (full || x + childWidth > finalSize.Width)
            {
                full = true;    
                child.Arrange(new Rect(finalSize.Width, 0, childWidth, finalSize.Height));
                continue;
            }
            child.Arrange(new Rect(x, 0, childWidth, finalSize.Height));
            x += childWidth;
        }
        return finalSize;
    }
}
