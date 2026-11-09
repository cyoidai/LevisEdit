using System.Collections.ObjectModel;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using DynamicData;
using DynamicData.Binding;
using LevisEdit.Document;
using LevisEdit.UI.Base;

namespace LevisEdit.UI.Controls;

public partial class StyleEditor : DialogBase, IDisposable
{
    private IDisposable? m_subscription;
    private enum ConfigurationPanel { None, TextStyle }

    public StyleEditor()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<StyleEditor>(OnDocumentChanged);
        m_stylesList.SelectionChanged += OnSelectedStyleChanged;
        m_styleFilter.TextChanged += (o, e) => PopulateStylesList();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleEditor, LevisDocument?>(nameof(Document));

    private void OnSelectedStyleChanged(object? sender, SelectionChangedEventArgs eventArgs)
    {
        IStyle? style = (IStyle?)m_stylesList.SelectedItem;
        if (style is TextStyle textStyle)
        {
            m_editCarousel.SelectedIndex = (int)ConfigurationPanel.TextStyle;
            m_textStyleEdit.TextStyle = textStyle;
        }
        else
        {
            m_editCarousel.SelectedIndex = (int)ConfigurationPanel.None;
        }
    }

    private void PopulateStylesList()
    {
        m_subscription?.Dispose();
        if (Document is null)
        {
            m_stylesList.ItemsSource = null;
            return;
        }
        IObservable<Func<IStyle, bool>> filterPredicate = m_styleFilter
            .WhenPropertyChanged(p => p.Text)
            .Select(query => new Func<IStyle, bool>(style => FilterStyle(style, query.Value)));

        ReadOnlyObservableCollection<IStyle> filteredStyles;
        m_subscription = Document.Styles
            .ToObservableChangeSet()
            .Filter(filterPredicate)
            .Bind(out filteredStyles)
            .Subscribe();
        m_stylesList.ItemsSource = filteredStyles;
    }

    private static bool FilterStyle(IStyle style, string? query)
    {
        if (string.IsNullOrWhiteSpace(query))
            return true;
        return style.Name.Contains(query, StringComparison.OrdinalIgnoreCase);
    }

    private void OnDocumentChanged(StyleEditor control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        PopulateStylesList();
    }

    private void OpenCreateStyleFlyout(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_createStyleButton.Flyout is null)
            return;
        if (m_createStyleButton.Flyout.IsOpen)
            m_createStyleButton.Flyout.Hide();
        else
            m_createStyleButton.Flyout.ShowAt(m_createStyleButton);
    }

    private void CreateTextStyle(object? sender, RoutedEventArgs eventArgs)
        => CreateStyle(new TextStyle("unnamed text style"));
    private void CreateStyle(IStyle style)
    {
        if (Document is null) return;
        Document.AddStyle(style);
        m_stylesList.SelectedItem = style;
    }

    private void DeleteStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_stylesList.SelectedItem is IStyle style && Document is not null)
            ConfirmDeleteStyle(this, Document, style);
    }

    public static void Open(LevisDocument document, IStyle? style = null)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null } desktop)
            _ = new StyleEditor() { Document = document, SelectedStyle = style }.ShowDialog(desktop.MainWindow);
    }

    public static void ConfirmDeleteStyle(Window owner, LevisDocument document, IStyle style)
    {
        MessageDialog dialog = MessageDialog.Warning($"""
            Are you sure you want to delete "{style.Name}"? All elements
            using this style will have their style reset.
            """,
            buttons: MessageDialog.StandardButton.Ok | MessageDialog.StandardButton.Cancel,
            defaultButton: MessageDialog.StandardButton.Cancel);
        Task<MessageDialog.StandardButton> task = dialog.ShowDialog<MessageDialog.StandardButton>(owner);
        dialog.Closed += (_, _) =>
        {
            if (task.Result == MessageDialog.StandardButton.Ok)
                document.RemoveStyle(style);
        };
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public IStyle? SelectedStyle
    {
        get => (IStyle?)m_stylesList.SelectedItem;
        set => m_stylesList.SelectedItem = value;
    }

    private void Close(object? sender, RoutedEventArgs eventArgs) => Close();

    public void Dispose()
    {
        m_subscription?.Dispose();
    }
}
