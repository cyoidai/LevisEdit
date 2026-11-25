using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Markup.Xaml;
using LevisEdit.Shell.Core;
using LevisEdit.Shell.UI.ViewModels;
using LevisEdit.Shell.UI.Views;

namespace LevisEdit.Shell.UI;

public partial class App : Application
{
    public override void Initialize()
    {
        AvaloniaXamlLoader.Load(this);
    }

    public override void OnFrameworkInitializationCompleted()
    {
        if (ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
        {
            desktop.MainWindow = new MainWindow
            {
                DataContext = new MainWindowViewModel(CoreApplication.Instance.DocumentManager),
            };
        }

        base.OnFrameworkInitializationCompleted();
    }
}
