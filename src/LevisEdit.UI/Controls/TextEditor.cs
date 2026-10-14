using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class TextEditor : UserControl
{
    public TextEditor()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<TextEditor>(OnDocumentChanged);
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<TextEditor, LevisDocument?>(nameof(Document));

    private void Render()
    {
        if (Document is null)
            m_root.Content = null;
        else
            m_root.Content = DocumentRenderer.RenderDocument(Document);
    }

    private void OnDocumentChanged(object? sender, EventArgs eventArgs)
    {
        Render();
    }

    private void OnDocumentChanged(TextEditor control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
            oldDocument.ContentChanged -= OnDocumentChanged;
        if (eventArgs.NewValue is LevisDocument newDocument)
            newDocument.ContentChanged += OnDocumentChanged;
        Render();
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
