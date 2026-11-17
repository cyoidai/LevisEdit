using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Controls.Primitives;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml;
using Avalonia.Threading;
using Avalonia.VisualTree;
using LevisEdit.Document;
using LevisEdit.UI.Base;

namespace LevisEdit.UI.Controls;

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