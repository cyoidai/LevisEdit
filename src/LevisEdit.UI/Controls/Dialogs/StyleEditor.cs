using System.Collections.ObjectModel;
using System.Reactive.Linq;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using Avalonia.Platform.Storage;
using DynamicData;
using DynamicData.Binding;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Base;
using IStyle = LevisEdit.Document.IStyle;

namespace LevisEdit.UI.Controls.Dialogs;

public partial class StyleEditor : DialogBase, IDisposable
{
    private IDisposable? m_subscription;
    private enum ConfigurationPanel { None, TextStyle, ImageStyle }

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
        else if (style is ImageStyle imageStyle)
        {
            m_editCarousel.SelectedIndex = (int)ConfigurationPanel.ImageStyle;
            m_imageStyleEdit.ImageStyle = imageStyle;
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
    private void CreateImageStyle(object? sender, RoutedEventArgs eventArgs)
        => CreateStyle(new ImageStyle("unnamed image style"));
    private void CreateStyle(IStyle style)
    {
        if (Document is null) return;
        Document.AddStyle(style);
        m_stylesList.SelectedItem = style;
    }

    private async void DeleteStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_stylesList.SelectedItem is IStyle style && Document is not null)
            await ConfirmDeleteStyle(this, Document, style);
    }

    private void DuplicateStyle(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_stylesList.SelectedItem is IStyle style && Document is not null)
        {
            IStyle copy = style.Copy();
            copy.Name = style.Name + " (copy)";
            Document.AddStyle(copy);
        }
    }

    private static Window GetActiveWindow()
    {
        Window? owner = null;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            owner = desktop.MainWindow;
        if (owner is null)
            throw new InvalidOperationException("Cannot find active window");
        return owner;
    }

    public async Task<bool> WriteStyleFile()
    {
        var path = await GetActiveWindow().StorageProvider.SaveFilePickerAsync(
                new FilePickerSaveOptions()
                {
                    Title = "Select a Folder",
                    SuggestedFileName = Path.GetFileNameWithoutExtension(Document.FileName)+".style",
                    DefaultExtension = ".style",
                    ShowOverwritePrompt = true,
                }
            );

        if (path is null)
            return false;
        StyleJsonConverter.Write(Document, path.Path.AbsolutePath);
        return true;
    }

    /// <summary>
    /// Copies styles from a user-selected chosen document and adds them to
    /// the currently opened document.
    /// </summary>
    /// <param name="ignoreSameName">
    /// If true, styles with the same name are ignored. Otherwise, they will be
    /// automatically renamed when copied.
    /// </param>
    /// <returns></returns>
    public async Task<bool> ImportStylesAsync(bool ignoreSameName)
    {
        if (Document is null) return false;
        FilePickerFileType levisDocumentType = new("Levis Document"){ Patterns = ["*.levis", "*.json","*.style"] };
        Window owner = GetActiveWindow();
        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Open Document",
            AllowMultiple = false,
            FileTypeFilter = [levisDocumentType],
            SuggestedFileType = levisDocumentType
        });
        if (files.Count >= 1)
        {
            IStorageFile file = files.First();
            ObservableCollection<IStyle> importee;
            if (Path.GetExtension(file.Path.LocalPath)==".style")
            {

                importee = StyleJsonConverter.Read(file.Path.LocalPath);
            }
            else
            {
                importee = DocumentJsonConverter.Read(file.Path.LocalPath).Styles;
            }
                foreach (IStyle style in importee)
                {
                    if (Document.Styles.Any(s => s.Name == style.Name))
                    {
                        if (ignoreSameName) continue;
                        style.Name = $"{style.Name} (New)";
                    }
                    Document.AddStyle(style);
                }
                return true;
        }
        return false;
    }


    private async void SaveStyleFile(object? sender, RoutedEventArgs e)
    {
        await WriteStyleFile();
    }
    private async void ImportStyles(object? sender, RoutedEventArgs e)
    {
        await ImportStylesAsync(ignoreSameName: false);
    }

    private async void ImportUniqueStyles(object? sender, RoutedEventArgs e)
    {
        await ImportStylesAsync(ignoreSameName: true);
    }

    public static void Open(LevisDocument document, IStyle? style = null)
    {
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null } desktop)
            _ = new StyleEditor() { Document = document, SelectedStyle = style }.ShowDialog(desktop.MainWindow);
    }

    private static TextDecorationCollection? GetDecorations(TextStyle style)
    {
        var decorations = new TextDecorationCollection();

        if (style.IsUnderline)
            decorations.Add(TextDecorations.Underline[0]);

        if (style.IsStrikethrough)
            decorations.Add(TextDecorations.Strikethrough[0]);

        return decorations.Count > 0 ? decorations : null;
    }

    public static async Task ConfirmDeleteStyle(
        Window owner,
        LevisDocument document,
        IStyle style)
    {
        var wordsUsingStyle = document.Words
            .Where(word => word.Style == style)
            .ToList();

        if (wordsUsingStyle.Count > 0)
        {
            var selected = await StyleReplacer.Show(
                owner,
                "Select a replacement style:",
                document.Styles.Where(s => s != style));
            if (selected == null)
                return;
            foreach (IWord word in wordsUsingStyle)
            {
                word.Style = selected;
            }
        }
        else
        {
            MessageDialog dialog = MessageDialog.Warning($"""
                                                          Are you sure you want to delete "{style.Name}"?
                                                          """,
                buttons: MessageDialog.StandardButton.Ok |
                         MessageDialog.StandardButton.Cancel,
                defaultButton: MessageDialog.StandardButton.Cancel);

            var result = await dialog.ShowDialog<MessageDialog.StandardButton>(owner);

            if (result != MessageDialog.StandardButton.Ok)
                return;
        }
        document.RemoveStyle(style);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close();
            goto handled;
        }
        base.OnKeyDown(e);
        return;
    handled:
        e.Handled = true;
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
