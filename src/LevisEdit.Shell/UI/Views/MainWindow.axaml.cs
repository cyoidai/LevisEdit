using Avalonia.Controls;
using Avalonia.Interactivity;
using LevisEdit.Shell.Core;

namespace LevisEdit.Shell.UI.Views;

public partial class MainWindow : Window
{
    public MainWindow()
    {
        InitializeComponent();
    }

    public void Close(object? sender, RoutedEventArgs eventArgs)
    {
        Close();
    }
}
