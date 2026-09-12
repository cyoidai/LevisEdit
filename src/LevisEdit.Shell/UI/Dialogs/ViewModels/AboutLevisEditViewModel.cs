using LevisEdit.Shell.Core;

namespace LevisEdit.Shell.UI.ViewModels;

public class AboutLevisEditViewModel : ViewModelBase
{
    public static string Name => CoreApplication.ApplicationName;
}
