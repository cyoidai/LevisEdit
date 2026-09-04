using CommunityToolkit.Mvvm.ComponentModel;

namespace LevisEdit.Shell.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    [ObservableProperty]
    public partial string Greeting { get; set; } = "Welcome to Avalonia!";
}
