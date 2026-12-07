using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;
using LevisEdit.Document;
using LevisEdit.Shell.Core;
using LevisEdit.Shell.UI.ViewModels;
using LevisEdit.UI.Controls.Dialogs;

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
    /// <param name="factory">
    /// If not null, this will be used to for document creation instead of the
    /// default document constructor.
    /// </param>
    /// <returns>
    /// Returns true if the operation was successful, false if any step failed.
    /// </returns>
    public static async Task<bool> NewDocumentAsync(Func<LevisDocument>? factory = null)
    {
        if (!await CloseDocumentAsync())
            return false;
        CoreApplication.Instance.DocumentManager.Create(factory);
        return true;
    }

    public static async Task<bool> OpenDocumentAsync()
    {
        FilePickerFileType levisDocumentType = new("Levis Document")
        {
            Patterns = ["*.levis", "*.txt"]
        };
        IReadOnlyList<IStorageFile> files = await DialogService.OpenFilePickerAsync(new FilePickerOpenOptions()
        {
            Title = "Open Document",
            AllowMultiple = false,
            FileTypeFilter = [levisDocumentType],
            SuggestedFileType = levisDocumentType
        });
        if (files.Count >= 1)
        {
            IStorageFile file = files.First();
            if (!await CloseDocumentAsync())
                return false;
            try
            {
                CoreApplication.Instance.DocumentManager.Open(file.Path.LocalPath);
                return true;
            }
            catch (Exception e)
            {
                await ErrorAsync(e);
            }
        }
        return false;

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
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null)
            return true;
        if (document.IsTemporary)
            return await WriteDocument(document, saveAs: true);
        else
            return await WriteDocument(document, saveAs: false);
    }

    /// <summary>
    /// Saves the current document as a file to disk.
    /// </summary>
    public static async Task<bool> SaveAsAsync()
    {
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null) return true;
        return await WriteDocument(document, saveAs: true);
    }

    public static async Task<bool> SaveAsCopyAsync()
    {
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null) return true;
        return await WriteDocument(document, saveAs: true, copy: true);
    }

    private static async Task<bool> WriteDocument(LevisDocument document, bool saveAs, bool copy = false)
    {
        if (saveAs)
        {
            IStorageFile? file = await PickSaveLocation(document);
            if (file is null)
                return false;
            try
            {
                if (copy)
                {
                    using FileStream stream = File.Create(file.Path.LocalPath);
                    document.WriteTo(stream);
                    return true;
                }
                else
                {
                    FileStream stream = File.Create(file.Path.LocalPath);
                    document.Write(stream);
                    return true;
                }
            }
            catch (IOException e)
            {
                await ErrorAsync(e);
            }
        }
        else
        {
            try
            {
                document.Write();
                return true;
            }
            catch (IOException e)
            {
                await ErrorAsync(e);
            }
        }
        return false;
    }

    private static async Task<IStorageFile?> PickSaveLocation(LevisDocument document)
    {
        FilePickerFileType levisDocumentBinaryType = new("Levis Document") { Patterns = ["*.levis"] };
        FilePickerSaveOptions options = new()
        {
            Title = $"Choose a save location for {document.FileName ?? LevisDocument.UNTITLED_DOCUMENT}",
            SuggestedFileName = document.FileName is null
                ? LevisDocument.UNTITLED_DOCUMENT
                : document.FileName,
            ShowOverwritePrompt = true,
            FileTypeChoices = [levisDocumentBinaryType],
            SuggestedFileType = levisDocumentBinaryType
        };
        IStorageFile? file = await DialogService.SaveFilePickerAsync(options);
        return file;
    }

    public static async Task OpenStyleEditorAsync()
    {
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null) return;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            if (desktop.MainWindow is not null)
                await new StyleEditor() { Document = document }
                    .ShowDialog(desktop.MainWindow);
    }

    public static async Task OpenPageSetupAsync()
    {
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null) return;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            if (desktop.MainWindow is not null)
                await new PageSetup() { Document = document }
                    .ShowDialog(desktop.MainWindow);
    }

    public static async Task OpenDocumentDetailsAsync()
    {
        LevisDocument? document = CoreApplication.Instance.DocumentManager.Document;
        if (document is null) return;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            if (desktop.MainWindow is not null)
                await new DocumentDetails() { Document = document }
                    .ShowDialog(desktop.MainWindow);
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
