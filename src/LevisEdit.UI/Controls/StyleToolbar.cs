using System.Collections.ObjectModel;
using Avalonia;
using Avalonia.Controls;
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

    private void Hide(object? sender, RoutedEventArgs eventArgs)
        => SetCurrentValue(IsVisibleProperty, false);

    private void OpenStyleEditor(object? sender, RoutedEventArgs eventArgs)
        => ShowStyleEditor(null);

    private void OpenStyleEditorForStyle(object? sender, IStyle style)
        => ShowStyleEditor(style);

    private void ShowStyleEditor(IStyle? style)
    {
        if (Document is not null)
            StyleEditor.Open(Document, style);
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
