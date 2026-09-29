using CommunityToolkit.Mvvm.ComponentModel;
using LevisEdit.Document;

namespace LevisEdit.Shell.UI.ViewModels;

public partial class DocumentEditorViewModel : ObservableObject
{
    [ObservableProperty] private LevisDocument? m_document = null;
    [ObservableProperty] private string m_text = "";

    public DocumentEditorViewModel()
    {}

    partial void OnTextChanged(string value)
    {
        m_document?.Text = value;
    }
}
