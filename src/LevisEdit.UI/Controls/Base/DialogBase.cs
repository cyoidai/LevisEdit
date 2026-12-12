using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LevisEdit.UI.Controls.Base;

/// <summary>
/// This class provides a base class for dialog windows.
/// </summary>
public class DialogBase : Window
{
    public DialogBase()
        : base()
    {
        WindowStartupLocation = WindowStartupLocation.CenterOwner;
    }

    protected override void OnLoaded(RoutedEventArgs e)
    {
        base.OnLoaded(e);
        if (Owner is not null && Owner is Window window)
            Icon = window.Icon;
    }
}
