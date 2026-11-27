using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls.Dialogs;

public partial class StyleReplacer : Window
{
    public StyleReplacer(
        string message,
        IEnumerable<IStyle> options)
    {
        InitializeComponent();

        MessageText.Text = message;
        OptionsList.ItemsSource = options;

        OkButton.Click += (_, _) =>
            Close(OptionsList.SelectedItem);

        CancelButton.Click += (_, _) =>
            Close(null);
    }

    public static async Task<IStyle?>Show(
        Window owner,
        string message,
        IEnumerable<IStyle> options)
    {
        var dialog = new StyleReplacer(message, options)
        {
            Icon = owner.Icon
        };

        return (IStyle?)await dialog.ShowDialog<object?>(owner);
    }
}
