using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StyleGallery : UserControl
{
    public StyleGallery()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<StyleGallery>(OnDocumentChanged);
        m_quickStyles.SelectionChanged += OnStyleSelected;
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleGallery, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<StyleGallery, IStyle?>(nameof(SelectedStyle));

    private void OnStyleSelected(object? sender, SelectionChangedEventArgs eventArgs)
    {
        SelectedStyle = (IStyle?)m_quickStyles.SelectedItem;
    }

    private void OnDocumentChanged(StyleGallery control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        m_quickStyles.ItemsSource = Document?.Styles;
        ((MenuFlyout)m_allStyles.Flyout!).ItemsSource = Document?.Styles;
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public IStyle? SelectedStyle
    {
        get => GetValue(SelectedStyleProperty);
        private set => SetValue(SelectedStyleProperty, value);
    }
}
