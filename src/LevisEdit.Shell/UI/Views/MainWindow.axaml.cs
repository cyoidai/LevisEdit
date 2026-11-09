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

    private void ZoomIn(object? sender, RoutedEventArgs e)
    {
        m_documentEditor.Zoom += 0.25;
    }

    private void ZoomOut(object? sender, RoutedEventArgs e)
    {
        m_documentEditor.Zoom -= 0.25;
    }

    private void ZoomReset(object? sender, RoutedEventArgs e)
    {
        m_documentEditor.Zoom = 1.0;
    }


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
    public void Close(object? o, RoutedEventArgs e) => Close();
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
