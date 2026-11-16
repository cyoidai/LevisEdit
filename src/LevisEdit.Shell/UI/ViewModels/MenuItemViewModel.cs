using System.Collections.ObjectModel;
using System.Windows.Input;

namespace LevisEdit.Shell.UI.ViewModels;

public class MenuItemViewModel
{
    public string Header { get; set; } = string.Empty;
    public ICommand? Command { get; set; }
    public object? CommandParameter { get; set; }
    public ObservableCollection<MenuItemViewModel>? SubItems { get; set; }
}
