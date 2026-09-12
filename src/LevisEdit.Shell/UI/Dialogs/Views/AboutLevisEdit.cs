using Avalonia.Interactivity;
using LevisEdit.Shell.UI.Base;

namespace LevisEdit.Shell.UI.Views;

public partial class AboutLevisEdit : DialogBase
{
    public AboutLevisEdit()
    {
        InitializeComponent();
    }

    public void Close(object? sender, RoutedEventArgs eventArgs) => Close();
}
