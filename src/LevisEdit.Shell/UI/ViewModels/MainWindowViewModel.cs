using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Avalonia;
using Avalonia.Styling;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using LevisEdit.Document;
using LevisEdit.Shell.Core;
using LevisEdit.Shell.UI.Base;

namespace LevisEdit.Shell.UI.ViewModels;

public partial class MainWindowViewModel : ViewModelBase
{
    public bool IsWelcomeVisible => Document is null;
    public bool IsEditorVisible => Document is not null;
    private readonly DocumentManager m_documentManager;
    public enum MainContentPage { Welcome, Editor }
    private MainContentPage m_selectedMainContentPage;
    public MainContentPage SelectedMainContentPage
    {
        get => m_selectedMainContentPage;
        set
        {
            if (value == MainContentPage.Editor && Document is null)
            {
                return;
            }
            SetProperty(ref m_selectedMainContentPage, value);
        }
    }
    [ObservableProperty] private LevisDocument? m_document = null;
    [ObservableProperty] private string m_title = CoreApplication.ApplicationName;

    public MainWindowViewModel(DocumentManager documentManager)
    {
        m_documentManager = documentManager;
        Document = m_documentManager.Document;
        m_documentManager.DocumentOpened += OnDocumentOpened;
        m_documentManager.DocumentClosed += OnDocumentClosed;
        if (m_documentManager.IsOpen)
            OnDocumentOpened(null, m_documentManager.Document!);
    }

    private void OnDocumentOpened(object? sender, LevisDocument document)
    {
        Document = document;
        SetWindowTitle();
        document.PathChanged += OnDocumentPathChanged;
        document.IsDirtyChanged += OnDocumentIsDirtyChanged;
        SelectedMainContentPage = MainContentPage.Editor;
        OnPropertyChanged(nameof(IsWelcomeVisible));
        OnPropertyChanged(nameof(IsEditorVisible));
    }

    private void OnDocumentClosed(object? sender, LevisDocument document)
    {
        Document = null;
        document.PathChanged -= OnDocumentPathChanged;
        document.IsDirtyChanged -= OnDocumentIsDirtyChanged;
        SetWindowTitle();
        SelectedMainContentPage = MainContentPage.Welcome;
        OnPropertyChanged(nameof(IsWelcomeVisible));
        OnPropertyChanged(nameof(IsEditorVisible));
    }

    private void OnDocumentPathChanged(object? sender, string path) => SetWindowTitle();
    private void OnDocumentIsDirtyChanged(object? sender, bool isDirty) => SetWindowTitle();

    [RelayCommand] public static async Task New(Func<LevisDocument>? factory = null) => await CommonActions.NewDocumentAsync(factory);
    [RelayCommand] public static async Task Open() => await CommonActions.OpenDocumentAsync();
    [RelayCommand] public static async Task Save() => await CommonActions.SaveAsync();
    [RelayCommand] public static async Task SaveAs() => await CommonActions.SaveAsAsync();
    [RelayCommand] public static async Task SaveAsCopy() => await CommonActions.SaveAsCopyAsync();
    [RelayCommand] public static async Task PageSetup() => await CommonActions.OpenPageSetupAsync();
    [RelayCommand] public static async Task StyleEditor() => await CommonActions.OpenStyleEditorAsync();
    [RelayCommand] public static async Task DocumentDetails() => await CommonActions.OpenDocumentDetailsAsync();
    [RelayCommand] public static async Task Close() => await CommonActions.CloseDocumentAsync();
    [RelayCommand] public static async Task Options() => await CommonActions.NotImplementedAsync();
    [RelayCommand] public static async Task AboutLevisEdit() => await DialogService.ShowDialogAsync(new AboutLevisEditViewModel());

    public IEnumerable<MenuItemViewModel> Templates
        => DocumentTemplates.Templates.Select(template
            => new MenuItemViewModel(){ Header = template.Name, Command = NewCommand, CommandParameter = template.Factory });

    public static bool IsDefaultTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Default;
    public static bool IsLightTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Light;
    public static bool IsDarkTheme => Application.Current?.RequestedThemeVariant == ThemeVariant.Dark;
    [RelayCommand] public static async Task SetDefaultTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Default;
    [RelayCommand] public static async Task SetLightTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Light;
    [RelayCommand] public static async Task SetDarkTheme() => Application.Current?.RequestedThemeVariant = ThemeVariant.Dark;

    private void SetWindowTitle()
    {
        LevisDocument? document = m_documentManager.Document;
        if (document is null)
            Title = CoreApplication.ApplicationName;
        else
        {
            Title = document.FileName is null
                ? LevisDocument.UNTITLED_DOCUMENT
                : document.FileName;
            if (document.IsDirty)
                Title += "*";
        }
    }
}
