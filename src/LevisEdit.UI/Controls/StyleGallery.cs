using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Dialogs;

namespace LevisEdit.UI.Controls;

public partial class StyleGallery : UserControl
{
    private const double ExpandedMaxHeightFraction = 2.0 / 3;
    private const double ExpandedBottomGap = 12;

    private TopLevel? m_expandedTopLevel;
    private double m_collapsedHeight;

    public StyleGallery()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleGallery, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<StyleGallery, IStyle?>(nameof(SelectedStyle));
    public static readonly StyledProperty<bool> IsExpandedProperty
        = AvaloniaProperty.Register<StyleGallery, bool>(nameof(IsExpanded));
    public static readonly StyledProperty<int> VisibleRowProperty
        = AvaloniaProperty.Register<StyleGallery, int>(nameof(VisibleRow));
    public static readonly StyledProperty<int> RowCountProperty
        = AvaloniaProperty.Register<StyleGallery, int>(nameof(RowCount));
    public static readonly StyledProperty<bool> HasOverflowProperty
        = AvaloniaProperty.Register<StyleGallery, bool>(nameof(HasOverflow));
    public static readonly StyledProperty<bool> CanShowPreviousRowProperty
        = AvaloniaProperty.Register<StyleGallery, bool>(nameof(CanShowPreviousRow));
    public static readonly StyledProperty<bool> CanShowNextRowProperty
        = AvaloniaProperty.Register<StyleGallery, bool>(nameof(CanShowNextRow));
    public static readonly StyledProperty<double> CompactWidthProperty
        = AvaloniaProperty.Register<StyleGallery, double>(nameof(CompactWidth));

    public event EventHandler<IStyle>? EditStyleRequested;

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public IStyle? SelectedStyle
    {
        get => GetValue(SelectedStyleProperty);
        set => SetValue(SelectedStyleProperty, value);
    }

    public bool IsExpanded
    {
        get => GetValue(IsExpandedProperty);
        set => SetValue(IsExpandedProperty, value);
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

    public bool HasOverflow
    {
        get => GetValue(HasOverflowProperty);
        private set => SetValue(HasOverflowProperty, value);
    }

    public bool CanShowPreviousRow
    {
        get => GetValue(CanShowPreviousRowProperty);
        private set => SetValue(CanShowPreviousRowProperty, value);
    }

    public bool CanShowNextRow
    {
        get => GetValue(CanShowNextRowProperty);
        private set => SetValue(CanShowNextRowProperty, value);
    }

    public double CompactWidth
    {
        get => GetValue(CompactWidthProperty);
        private set => SetValue(CompactWidthProperty, value);
    }

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == RowCountProperty)
            HasOverflow = RowCount > 1;
        if (change.Property == HasOverflowProperty && !HasOverflow)
            IsExpanded = false;
        if (change.Property == IsExpandedProperty)
        {
            TrackTopLevel(IsExpanded);
            ScrollViewer.SetVerticalScrollBarVisibility(
                m_quickStyles, IsExpanded ? ScrollBarVisibility.Auto : ScrollBarVisibility.Disabled);
            LimitExpandedHeight();
            if (IsExpanded)
                Dispatcher.UIThread.Post(() =>
                {
                    int index = m_quickStyles.SelectedIndex;
                    if (IsExpanded && index >= 0 && index < m_quickStyles.ItemCount)
                        m_quickStyles.ScrollIntoView(index);
                }, DispatcherPriority.Loaded);
        }
        if (change.Property == IsExpandedProperty || change.Property == VisibleRowProperty || change.Property == RowCountProperty)
        {
            CanShowPreviousRow = !IsExpanded && VisibleRow > 0;
            CanShowNextRow = !IsExpanded && VisibleRow < RowCount - 1;
        }
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        Size size = base.MeasureOverride(availableSize);
        if (!IsExpanded)
        {
            m_collapsedHeight = size.Height;
            return size;
        }
        return new Size(size.Width, Math.Min(m_collapsedHeight, size.Height));
    }

    protected override Size ArrangeOverride(Size finalSize)
    {
        double contentHeight = Content is Control content ? content.DesiredSize.Height : 0;
        base.ArrangeOverride(new Size(finalSize.Width, Math.Max(finalSize.Height, contentHeight)));
        UpdateCompactWidth(finalSize.Width);
        return finalSize;
    }

    private void UpdateCompactWidth(double width)
    {
        if (m_quickStyles.ItemsPanelRoot is not Panel panel)
            return;
        double widestStyle = panel.Children.Count == 0 ? 0 : panel.Children.Max(child => child.DesiredSize.Width);
        CompactWidth = width - panel.Bounds.Width + widestStyle;
    }

    protected override void OnDetachedFromVisualTree(VisualTreeAttachmentEventArgs e)
    {
        base.OnDetachedFromVisualTree(e);
        IsExpanded = false;
    }

    private void TrackTopLevel(bool track)
    {
        if (m_expandedTopLevel is not null)
        {
            m_expandedTopLevel.RemoveHandler(PointerPressedEvent, CollapseOnOutsideClick);
            m_expandedTopLevel.SizeChanged -= LimitExpandedHeightOnResize;
        }
        m_expandedTopLevel = track ? TopLevel.GetTopLevel(this) : null;
        if (m_expandedTopLevel is not null)
        {
            m_expandedTopLevel.AddHandler(PointerPressedEvent, CollapseOnOutsideClick, RoutingStrategies.Tunnel, handledEventsToo: true);
            m_expandedTopLevel.SizeChanged += LimitExpandedHeightOnResize;
        }
    }

    private void LimitExpandedHeight()
    {
        if (m_expandedTopLevel is null)
        {
            m_quickStyles.MaxHeight = double.PositiveInfinity;
            return;
        }
        double windowHeight = m_expandedTopLevel.Bounds.Height;
        double top = m_quickStyles.TranslatePoint(default, m_expandedTopLevel)?.Y ?? 0;
        m_quickStyles.MaxHeight = Math.Max(0, Math.Min(windowHeight * ExpandedMaxHeightFraction, windowHeight - top - ExpandedBottomGap));
    }

    private void LimitExpandedHeightOnResize(object? sender, SizeChangedEventArgs eventArgs)
    {
        LimitExpandedHeight();
    }

    private void CollapseOnOutsideClick(object? sender, PointerPressedEventArgs eventArgs)
    {
        if (eventArgs.Source is not Visual source || (source != this && !this.IsVisualAncestorOf(source)))
            IsExpanded = false;
    }

    private static ListBoxItem? StyleItemFromSource(RoutedEventArgs eventArgs)
        => (eventArgs.Source as Visual)?.FindAncestorOfType<ListBoxItem>(includeSelf: true);

    private void CollapseOnStyleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (StyleItemFromSource(eventArgs) is not null)
            IsExpanded = false;
    }

    private void EditStyleOnDoubleTapped(object? sender, TappedEventArgs eventArgs)
    {
        if (StyleItemFromSource(eventArgs)?.DataContext is IStyle style)
        {
            eventArgs.Handled = true;
            EditStyleRequested?.Invoke(this, style);
        }
    }

    private void NewTextStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (Document is null)
            return;
        TextStyle style = new TextStyle("unnamed text style");
        Document.AddStyle(style);
        EditStyleRequested?.Invoke(this, style);
    }

    private void EditStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if ((sender as MenuItem)?.DataContext is IStyle style)
            EditStyleRequested?.Invoke(this, style);
    }

    private async void DeleteStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if ((sender as MenuItem)?.DataContext is IStyle style && Document is not null && TopLevel.GetTopLevel(this) is Window owner)
            await StyleEditor.ConfirmDeleteStyle(owner, Document, style);
    }

    private void ToggleExpanded(object? sender, RoutedEventArgs eventArgs)
    {
        IsExpanded = !IsExpanded;
    }

    private void ShowPreviousRow(object? sender, RoutedEventArgs eventArgs)
    {
        if (CanShowPreviousRow)
            VisibleRow--;
    }

    private void ShowNextRow(object? sender, RoutedEventArgs eventArgs)
    {
        if (CanShowNextRow)
            VisibleRow++;
    }
}
