using System;
using System.Threading.Tasks;
using LevisEdit.Shell.Core;
using LevisEdit.Shell.UI.ViewModels;

namespace LevisEdit.Shell.UI.Base;

/// <summary>
/// This class is a collection of common actions involving the UI that are
/// generally needed by more than just a single component.
/// </summary>
public static class CommonActions
{
    public static async Task NewDocumentAsync()
    {
        CoreApplication.Instance.DocumentManager.Create();
    }

    public static async Task OpenDocumentAsync()
    {
        await NotImplementedAsync();
    }

    /// <summary>
    /// Saves the current document to disk. For temporary documents, this
    /// function will handle the save as case.
    /// </summary>
    public static async Task SaveAsync()
    {
        await NotImplementedAsync();
    }

    /// <summary>
    /// Saves the current document as a file to disk.
    /// </summary>
    public static async Task SaveAsAsync()
    {
        await NotImplementedAsync();
    }

    public static async Task SaveAsCopyAsync()
    {
        await NotImplementedAsync();
    }

    public static async Task SaveAllAsync()
    {
        await NotImplementedAsync();
    }

    public static async Task<MessageDialogViewModel.StandardButton?> NotImplementedAsync()
        => await ErrorAsync("Not implemented");
    public static async Task<MessageDialogViewModel.StandardButton?> ErrorAsync(Exception e)
        => await ErrorAsync(e.ToString());
    public static async Task<MessageDialogViewModel.StandardButton?> ErrorAsync(string error)
    {
        return await DialogService.ShowDialogAsync<MessageDialogViewModel.StandardButton?>(
            MessageDialogViewModel.Error(error)
        );
    }
}
