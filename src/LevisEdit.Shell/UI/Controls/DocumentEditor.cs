using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.Shell.UI.Controls;

public partial class DocumentEditor : UserControl
{
    public DocumentEditor()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditor, LevisDocument?>(nameof(Document));

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
