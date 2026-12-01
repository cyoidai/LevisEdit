using System.Threading.Tasks;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LevisEdit.Shell.UI.Base;

namespace LevisEdit.Shell.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    private void Undo(object? sender, RoutedEventArgs e) => m_documentEditor.Undo();
    private void Redo(object? sender, RoutedEventArgs e) => m_documentEditor.Redo();

    private void Cut(object? sender, RoutedEventArgs e) => m_documentEditor.Cut();
    private void Copy(object? sender, RoutedEventArgs e) => m_documentEditor.Copy();
    private void Paste(object? sender, RoutedEventArgs e) => m_documentEditor.Paste();
    private void SelectAll(object? sender, RoutedEventArgs e) => m_documentEditor.SelectAll();

    private void Find(object? sender, RoutedEventArgs e) => m_documentEditor.OpenFindPopup();
    private void Replace(object? sender, RoutedEventArgs e) => m_documentEditor.OpenReplacePopup();

    private void ToggleToolbar(object? sender, RoutedEventArgs e) => m_documentEditor.ToggleToolbar();

    private void ZoomIn(object? sender, RoutedEventArgs e) => m_documentEditor.ZoomIn();
    private void ZoomOut(object? sender, RoutedEventArgs e) => m_documentEditor.ZoomOut();
    private void ZoomReset(object? sender, RoutedEventArgs e) => m_documentEditor.ZoomReset();

    private void Minimize(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState.Minimized;
    }

    private void Maximize(object? sender, RoutedEventArgs e)
    {
        WindowState = WindowState == WindowState.Maximized
            ? WindowState.Normal
            : WindowState.Maximized;
    }

    private bool canClose = false;
    private void Close(object? o, RoutedEventArgs e) => Close();
    public async Task RequestCloseAsync()
    {
        if (await CommonActions.CloseDocumentAsync())
        {
            canClose = true;
            Close();
        }
    }

    protected override void OnClosing(WindowClosingEventArgs e)
    {
        if (!canClose)
        {
            _ = RequestCloseAsync();
            e.Cancel = true;
        }
        base.OnClosing(e);
    }
}
