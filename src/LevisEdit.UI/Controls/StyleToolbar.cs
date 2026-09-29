using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StyleToolbar : UserControl
{
    private readonly ComboBox m_styleComboBox;

    public StyleToolbar()
    {
        InitializeComponent();
        m_styleComboBox = this.GetControl<ComboBox>("styles");
        DocumentProperty.Changed.AddClassHandler<StyleToolbar>((control, args) => control.OnDocumentChanged(args));
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleToolbar, LevisDocument?>(
            nameof(Document));

    private void OnDocumentChanged(AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.NewValue is LevisDocument document)
        {
            // m_styleComboBox.ItemsSource = document.Styles.Where(s => s is TextStyle);
            m_styleComboBox.Items.Clear();
            foreach (IStyle style in document.Styles)
                if (style is TextStyle textStyle)
                    m_styleComboBox.Items.Add(DocumentRenderer.RenderText(style.Name, textStyle));
        }
        else
        {
            m_styleComboBox.ItemsSource = null;
        }
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
