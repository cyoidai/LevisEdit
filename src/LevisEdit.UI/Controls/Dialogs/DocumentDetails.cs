using Avalonia;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Base;

namespace LevisEdit.UI.Controls.Dialogs;

public partial class DocumentDetails : DialogBase
{
    public DocumentDetails()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextCanvas, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);

    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument? document)
        => document ?? new LevisDocument();

    public LevisDocument Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
