using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Dialogs;

namespace LevisEdit.UI.Controls;

public partial class DocumentEditorContextMenu : ContextMenu
{
    private readonly TextStyle m_placeholderStyle = new("Select a Style");

    public DocumentEditorContextMenu()
    {
        InitializeComponent();
        Opening += (_, _) => UpdateItems();
    }

    protected override Type StyleKeyOverride => typeof(ContextMenu);

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditorContextMenu, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<DocumentEditorContextMenu, IStyle?>(nameof(SelectedStyle));
    public static readonly StyledProperty<TextCanvas?> TextCanvasProperty
        = AvaloniaProperty.Register<DocumentEditorContextMenu, TextCanvas?>(nameof(TextCanvas));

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

    public TextCanvas? TextCanvas
    {
        get => GetValue(TextCanvasProperty);
        set => SetValue(TextCanvasProperty, value);
    }

    private void UpdateItems()
    {
        bool hasSelection = TextCanvas is { HasSelection: true };
        m_cutItem.IsEnabled = hasSelection;
        m_copyItem.IsEnabled = hasSelection;

        bool hasStyles = Document is { Styles.Count: > 0 };
        m_styleDropdown.IsVisible = hasStyles;
        m_styleSeparator.IsVisible = hasStyles;
        m_styleDropdown.Header = SelectedStyle ?? m_placeholderStyle;
    }

    private void Cut(object? sender, RoutedEventArgs eventArgs) => TextCanvas?.Cut();
    private void Copy(object? sender, RoutedEventArgs eventArgs) => TextCanvas?.Copy();
    private void Paste(object? sender, RoutedEventArgs eventArgs) => _ = TextCanvas?.Paste();
    private void Undo(object? sender, RoutedEventArgs eventArgs) => TextCanvas?.Undo();
    private void Redo(object? sender, RoutedEventArgs eventArgs) => TextCanvas?.Redo();

    private void SelectStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source is MenuItem item && item != m_styleDropdown && item.DataContext is IStyle style)
            SelectedStyle = style;
    }

    private void LimitStyleListHeight(object? sender, RoutedEventArgs eventArgs)
    {
        if (eventArgs.Source != m_styleDropdown)
            return;
        Popup? popup = m_styleDropdown.GetVisualDescendants().OfType<Popup>().FirstOrDefault();
        if (popup?.Child is Control content
            && Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null } desktop)
            content.MaxHeight = desktop.MainWindow.Bounds.Height;
    }

    private void NewTextStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (Document is null)
            return;
        TextStyle style = new TextStyle("unnamed text style");
        Document.AddStyle(style);
        StyleEditor.Open(Document, style);
    }

    private void OpenStyleEditor(object? sender, RoutedEventArgs eventArgs)
    {
        if (Document is not null)
            StyleEditor.Open(Document);
    }
}
