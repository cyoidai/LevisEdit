using System;
using System.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.VisualTree;
using LevisEdit.Document;
using LevisEdit.UI.Controls;

namespace LevisEdit.Shell.UI.Controls;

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

    private void UpdateItems()
    {
        bool hasStyles = Document is { Styles.Count: > 0 };
        m_styleDropdown.IsVisible = hasStyles;
        m_styleSeparator.IsVisible = hasStyles;
        m_styleDropdown.Header = SelectedStyle ?? m_placeholderStyle;
    }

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
