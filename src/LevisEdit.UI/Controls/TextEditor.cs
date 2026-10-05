using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class TextEditor : UserControl
{
    public TextEditor()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<TextEditor>((control, args) => control.OnDocumentChanged(args));
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextEditor, LevisDocument>(nameof(Document));

    private void Clear()
    {
        m_root.Content = null;
    }

    private void Render()
    {
        Clear();
        m_root.Content = DocumentRenderer.RenderDocument(Document);
    }

    private void OnDocumentChanged(object? sender, EventArgs eventArgs)
    {
        Render();
    }

    private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
        {
            oldDocument.ContentChanged -= OnDocumentChanged;
        }
        if (eventArgs.NewValue is null)
        {
            Document = new LevisDocument();
            return;
        }
        if (eventArgs.NewValue is LevisDocument newDocument)
        {
            newDocument.ContentChanged += OnDocumentChanged;
        }
        Render();
    }

    public LevisDocument Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
