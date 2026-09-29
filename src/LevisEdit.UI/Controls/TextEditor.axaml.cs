using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class TextEditor : UserControl
{
    private readonly StackPanel m_page;
    private readonly TextStyle m_defaultStyle = new("default");

    public TextEditor()
    {
        InitializeComponent();
        m_page = this.GetControl<StackPanel>("page");
        DocumentProperty.Changed.AddClassHandler<TextEditor>((control, args) => control.OnDocumentChanged(args));
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextEditor, LevisDocument>(
            nameof(Document),
            defaultValue: new LevisDocument());

    private void Clear()
    {
        m_page.Children.Clear();
    }

    private void Render()
    {
        Clear();
        foreach (IWord word in Document.Words)
        {
            if (word is TextWord textWord)
            {
                TextStyle style = textWord.Style ?? m_defaultStyle;
                TextBlock textBlock = DocumentRenderer.RenderText(textWord.Text, style);
                m_page.Children.Add(textBlock);
            }
            else
                throw new NotSupportedException($"Unsupported type: {word.GetType().Name}");
        }
    }

    private void OnDocumentTextChanged(object? sender, EventArgs eventArgs)
    {
        Render();
    }

    private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
        {
            oldDocument.ContentChanged -= OnDocumentTextChanged;
        }
        if (eventArgs.NewValue is LevisDocument newDocument)
        {
            newDocument.ContentChanged += OnDocumentTextChanged;
        }
        else
            Document = new LevisDocument();
        Render();
    }

    public LevisDocument Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
