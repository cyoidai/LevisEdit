using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.Input;
using LevisEdit.Shell.UI.Base;

namespace LevisEdit.Shell.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public MainWindowViewModel()
    {}

    [RelayCommand]
    public static async Task New()
    {
        await CommonActions.NewDocumentAsync();
    }

    [RelayCommand]
    public static async Task Open()
    {
        await CommonActions.OpenDocumentAsync();
    }

    [RelayCommand]
    public static async Task Save()
    {
        await CommonActions.SaveAsync();
    }

    [RelayCommand]
    public static async Task SaveAs()
    {
        await CommonActions.SaveAsAsync();
    }

    [RelayCommand]
    public static async Task SaveAsCopy()
    {
        await CommonActions.SaveAsCopyAsync();
    }

    [RelayCommand]
    public static async Task SaveAll()
    {
        await CommonActions.SaveAllAsync();
    }

    [RelayCommand]
    public static async Task AboutLevisEdit()
    {
        await DialogService.ShowDialogAsync(new AboutLevisEditViewModel());
    }

    public static bool IsDefaultTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Default;
    public static bool IsLightTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Light;
    public static bool IsDarkTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Dark;
    [RelayCommand] public static async Task SetDefaultTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Default;
    [RelayCommand] public static async Task SetLightTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Light;
    [RelayCommand] public static async Task SetDarkTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Dark;
}
