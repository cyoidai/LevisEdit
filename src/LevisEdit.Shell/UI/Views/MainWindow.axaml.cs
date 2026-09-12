using Avalonia.Controls;
using Avalonia.Interactivity;
using LevisEdit.Shell.Core;

namespace LevisEdit.Shell.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
        Title = CoreApplication.ApplicationName;
    }

    public void OpenAboutLevisEdit(object? sender, RoutedEventArgs eventArgs)
    {
        AboutLevisEdit dialog = new();
        dialog.ShowDialog(this);
    }

    public void Close(object? sender, RoutedEventArgs eventArgs)
    {
        Close();
    }
}
