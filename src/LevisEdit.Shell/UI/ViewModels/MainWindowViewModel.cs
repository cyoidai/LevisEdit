using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.Input;

namespace LevisEdit.Shell.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel()
    {}

    public static bool IsDefaultTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Default;
    public static bool IsLightTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Light;
    public static bool IsDarkTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Dark;
    [RelayCommand] public static async Task SetDefaultTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Default;
    [RelayCommand] public static async Task SetLightTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Light;
    [RelayCommand] public static async Task SetDarkTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Dark;
}
