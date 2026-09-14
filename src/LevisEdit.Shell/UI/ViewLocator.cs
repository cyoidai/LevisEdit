using System;
using System.Diagnostics.CodeAnalysis;
using Avalonia.Controls;
using Avalonia.Controls.Templates;
using Dock.Model.Core;
using LevisEdit.Shell.UI.ViewModels;
using LevisEdit.Shell.UI.Views;

namespace LevisEdit.Shell.UI;

/// <summary>
/// Given a view model, returns the corresponding view if possible.
/// </summary>
[RequiresUnreferencedCode(
    "Default implementation of ViewLocator involves reflection which may be trimmed away.",
    Url = "https://docs.avaloniaui.net/docs/concepts/view-locator")]
public class ViewLocator : IDataTemplate
{
    public Control Build(object? param)
    {
        ArgumentNullException.ThrowIfNull(param);

        return param switch
        {
            AboutLevisEditViewModel => new AboutLevisEdit(),
            MessageDialogViewModel => new MessageDialog(),
            _ => new TextBlock { Text = $"No view for {param.GetType().Name}" }
        };
    }

    public bool Match(object? data)
    {
        return data is ViewModelBase or IDockable;
    }
}
