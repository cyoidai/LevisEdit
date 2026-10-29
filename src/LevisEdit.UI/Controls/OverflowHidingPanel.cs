using System;
using System.Collections.Generic;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data;

namespace LevisEdit.UI.Controls;

public class OverflowHidingPanel : Panel
{
    public static readonly StyledProperty<bool> IsWrappingProperty
        = AvaloniaProperty.Register<OverflowHidingPanel, bool>(nameof(IsWrapping));
    public static readonly StyledProperty<int> SelectedIndexProperty
        = AvaloniaProperty.Register<OverflowHidingPanel, int>(nameof(SelectedIndex), -1);
    public static readonly StyledProperty<int> VisibleRowProperty
        = AvaloniaProperty.Register<OverflowHidingPanel, int>(
            nameof(VisibleRow), defaultBindingMode: BindingMode.TwoWay);
    public static readonly StyledProperty<int> RowCountProperty
        = AvaloniaProperty.Register<OverflowHidingPanel, int>(
            nameof(RowCount), defaultBindingMode: BindingMode.OneWayToSource);

    private int[] m_rowOfChild = [];
    private double m_lastWidth = double.NaN;
    private bool m_lastWrapping;
    private int m_lastSelectedIndex = -1;
    private int m_lastChildCount = -1;

    static OverflowHidingPanel()
    {
        AffectsMeasure<OverflowHidingPanel>(IsWrappingProperty, SelectedIndexProperty, VisibleRowProperty);
    }

    public OverflowHidingPanel()
    {
        ClipToBounds = true;
    }

    public bool IsWrapping
    {
        get => GetValue(IsWrappingProperty);
        set => SetValue(IsWrappingProperty, value);
    }

    public int SelectedIndex
    {
        get => GetValue(SelectedIndexProperty);
        set => SetValue(SelectedIndexProperty, value);
    }

    public int VisibleRow
    {
        get => GetValue(VisibleRowProperty);
        set => SetValue(VisibleRowProperty, value);
    }

    public int RowCount
    {
        get => GetValue(RowCountProperty);
        set => SetValue(RowCountProperty, value);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        var rowSizes = new List<Size>();
        m_rowOfChild = new int[Children.Count];
        double x = 0;
        double rowHeight = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            Control child = Children[i];
            child.Measure(Size.Infinity);
            Size size = child.DesiredSize;
            if (x > 0 && x + size.Width > availableSize.Width)
            {
                rowSizes.Add(new Size(x, rowHeight));
                x = 0;
                rowHeight = 0;
            }
            m_rowOfChild[i] = rowSizes.Count;
            x += size.Width;
            rowHeight = Math.Max(rowHeight, size.Height);
        }
        if (Children.Count > 0)
            rowSizes.Add(new Size(x, rowHeight));

        int visibleRow = UpdateVisibleRow(availableSize.Width, rowSizes.Count);

        if (rowSizes.Count == 0)
            return default;
        double width = rowSizes.Max(size => size.Width);
        double height = IsWrapping ? rowSizes.Sum(size => size.Height) : rowSizes[visibleRow].Height;
        return new Size(width, height);
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double x = 0;
        double y = 0;
        double rowHeight = 0;
        int row = 0;
        for (int i = 0; i < Children.Count; i++)
        {
            Control child = Children[i];
            Size size = child.DesiredSize;
            if (m_rowOfChild[i] != row)
            {
                row = m_rowOfChild[i];
                y += rowHeight;
                x = 0;
                rowHeight = 0;
            }
            if (IsWrapping)
                child.Arrange(new Rect(x, y, size.Width, size.Height));
            else if (row == VisibleRow)
                child.Arrange(new Rect(x, 0, size.Width, size.Height));
            else
                child.Arrange(new Rect(finalSize.Width, 0, size.Width, size.Height));
            x += size.Width;
            rowHeight = Math.Max(rowHeight, size.Height);
        }
        return finalSize;
    }
    private int UpdateVisibleRow(double width, int rowCount)
    {
        bool layoutChanged = width != m_lastWidth
            || IsWrapping != m_lastWrapping
            || SelectedIndex != m_lastSelectedIndex
            || Children.Count != m_lastChildCount;
        m_lastWidth = width;
        m_lastWrapping = IsWrapping;
        m_lastSelectedIndex = SelectedIndex;
        m_lastChildCount = Children.Count;

        int visibleRow = VisibleRow;
        if (layoutChanged && SelectedIndex >= 0 && SelectedIndex < m_rowOfChild.Length)
            visibleRow = m_rowOfChild[SelectedIndex];
        visibleRow = Math.Clamp(visibleRow, 0, Math.Max(rowCount - 1, 0));
        SetCurrentValue(VisibleRowProperty, visibleRow);
        SetCurrentValue(RowCountProperty, rowCount);
        return visibleRow;
    }
}
