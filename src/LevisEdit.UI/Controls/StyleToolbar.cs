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
        m_styleGallery.EditStyleRequested += OpenStyleEditorForStyle;
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleToolbar, LevisDocument?>(
            nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<StyleToolbar, IStyle?>(
            nameof(SelectedStyle));

    private void OpenStyleEditor(object? sender, RoutedEventArgs eventArgs)
        => ShowStyleEditor(null);

    private void OpenStyleEditorForStyle(object? sender, IStyle style)
        => ShowStyleEditor(style);

    private void ShowStyleEditor(IStyle? style)
    {
        if (Document is null)
            return;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            if (desktop.MainWindow is not null)
                _ = new StyleEditor() { Document = Document, SelectedStyle = style }
                    .ShowDialog(desktop.MainWindow);
    }

    public IStyle? SelectedStyle
    {
        get => GetValue(SelectedStyleProperty);
        set => SetValue(SelectedStyleProperty, value);
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
