using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StyleGallery : UserControl
{
    public StyleGallery()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<StyleGallery>((control, args) => control.OnDocumentChanged(args));
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleGallery, LevisDocument?>(
            nameof(Document));

    private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs eventArgs)
    {
        m_styles.ItemsSource = Document?.Styles;
        ((MenuFlyout)m_allStyles.Flyout!).ItemsSource = Document?.Styles;
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
