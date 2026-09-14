using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Platform.Storage;

namespace LevisEdit.Shell.UI.Base;

/// <summary>
/// This class allows for the usage of dialog windows view a view model context.
/// </summary>
public static class DialogService
{
    private static readonly ViewLocator s_viewLocator = new();

    private static Window GetActiveWindow()
    {
        Window? owner = null;
        if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
            owner = desktop.MainWindow;
        if (owner is null)
            throw new InvalidOperationException("Cannot find active window");
        return owner;
    }

    public static async Task ShowDialogAsync(object viewModel)
        => await ShowDialogAsync<bool?>(viewModel);
    public static async Task<TResult?> ShowDialogAsync<TResult>(object viewModel)
    {
        Window owner = GetActiveWindow();
        Control control = s_viewLocator.Build(viewModel);
        if (control is Window win)
        {
            control.DataContext = viewModel;
            return await win.ShowDialog<TResult?>(owner);
        }
        else
        {
            Window window = new(){ Content = control };
            return await window.ShowDialog<TResult?>(owner);
        }
    }

    public static async Task<IReadOnlyList<IStorageFile>> OpenFilePickerAsync(FilePickerOpenOptions options)
    {
        Window owner = GetActiveWindow();
        IReadOnlyList<IStorageFile> files = await owner.StorageProvider.OpenFilePickerAsync(options);
        return files;
    }

    public static async Task<IReadOnlyList<IStorageFolder>> OpenFolderPickerAsync(FolderPickerOpenOptions options)
    {
        Window owner = GetActiveWindow();
        IReadOnlyList<IStorageFolder> folders = await owner.StorageProvider.OpenFolderPickerAsync(options);
        return folders;
    }

    public static async Task<IStorageFile?> SaveFilePickerAsync(FilePickerSaveOptions options)
    {
        Window owner = GetActiveWindow();
        IStorageFile? file = await owner.StorageProvider.SaveFilePickerAsync(options);
        return file;
    }
}
