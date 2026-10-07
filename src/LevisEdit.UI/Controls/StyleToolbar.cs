using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StyleToolbar : UserControl
{
    public StyleToolbar()
    {
        InitializeComponent();
        m_styles.SelectionChanged += (o, e) => SelectedStyle = (IStyle?)m_styles.SelectedItem;
        DocumentProperty.Changed.AddClassHandler<StyleToolbar>((control, args) => control.OnDocumentChanged(args));
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleToolbar, LevisDocument?>(
            nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<StyleToolbar, IStyle?>(
            nameof(SelectedStyle));

    private void PopulateStylesList()
    {
        if (Document is null)
            m_styles.ItemsSource = null;
        else
            m_styles.ItemsSource = Document.Styles;
    }

    private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs eventArgs)
    {
        PopulateStylesList();
        m_gallery.Document = Document;
    }

    private void OpenStyleEditor(object? sender, RoutedEventArgs eventArgs)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            if (desktop.MainWindow is not null)
                _ = new StyleEditor() { Document = Document }
                    .ShowDialog(desktop.MainWindow);
    }

    public IStyle? SelectedStyle
    {
        get => GetValue(SelectedStyleProperty);
        private set => SetValue(SelectedStyleProperty, value);
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
