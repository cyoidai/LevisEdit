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
    /// <summary>
    /// Creates a new document. If an existing document is open and has unsaved
    /// work, the user will be prompted to save their changes.
    /// </summary>
    /// <returns>
    /// Returns true if the operation was successful, false if any step failed.
    /// </returns>
    public static async Task<bool> NewDocumentAsync()
    {
        if (!await CloseDocumentAsync())
            return false;
        CoreApplication.Instance.DocumentManager.Create();
        return true;
    }

    public static async Task OpenDocumentAsync()
    {
        await NotImplementedAsync();
    }

    /// <summary>
    /// Closes the currently open document, if any. If there is unsaved work,
    /// the user will be prompted to save the document.
    /// </summary>
    /// <returns>
    /// Returns true if the document was successfully saved or if no document
    /// was opened to begin with. Returns false if any action was not
    /// successful. For instance, the user closed the save dialog.
    /// </returns>
    public static async Task<bool> CloseDocumentAsync()
    {
        if (CoreApplication.Instance.DocumentManager.HasUnsavedWork)
        {
            MessageDialogViewModel.StandardButton? result = await DialogService
                .ShowDialogAsync<MessageDialogViewModel.StandardButton?>(
                    MessageDialogViewModel.Warning(
                        "Confirm action",
                        "You have unsaved changes. Are you sure you want to discard these changes?",
                        MessageDialogViewModel.StandardButton.Save
                            | MessageDialogViewModel.StandardButton.Discard
                            | MessageDialogViewModel.StandardButton.Cancel,
                        MessageDialogViewModel.StandardButton.Save
                    )
            );
            if (result == MessageDialogViewModel.StandardButton.Save)
            {
                if (!await SaveAsync())
                    return false;
            }
            if (result == MessageDialogViewModel.StandardButton.Cancel)
                return false;
        }
        CoreApplication.Instance.DocumentManager.Close();
        return true;
    }

    /// <summary>
    /// Saves the current document to disk. For temporary documents, this
    /// function will handle the save as case.
    /// </summary>
    public static async Task<bool> SaveAsync()
    {
        await NotImplementedAsync();
        return true;
    }

    /// <summary>
    /// Saves the current document as a file to disk.
    /// </summary>
    public static async Task<bool> SaveAsAsync()
    {
        await NotImplementedAsync();
        return true;
    }

    public static async Task<bool> SaveAsCopyAsync()
    {
        await NotImplementedAsync();
        return true;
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
