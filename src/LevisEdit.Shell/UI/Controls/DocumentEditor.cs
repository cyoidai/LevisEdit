using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.Shell.UI.Controls;

public partial class DocumentEditor : UserControl
{
    public DocumentEditor()
    {
        InitializeComponent();
        m_textBox.Text = """
            Lorem ipsum dolor sit amet, consectetur adipiscing elit. Occaecat totam aut quisquam quasi officia magni minim amet exercitation magni amet consequuntur proident quae quisquam. Fugit ratione architecto odit eaque eius illo magni modi ullamco voluptatem architecto adipisci culpa adipiscing qui occaecat. Nulla dolorem ipsa modi sint rem ut non ullamco magni fugit non irure aliqua consequat.
            Nisi beatae amet labore elit illo ea nemo cillum incididunt aute dolorem. Aliqua quam quia adipiscing in nisi nisi nemo consequat consectetur totam. Porro amet illo aut adipiscing magnam totam aute labore ut dolore ad quia. Esse porro vitae magnam voluptate exercitation aperiam ea veritatis eiusmod duis. Enim reprehenderit amet eaque porro dicta do odit eius ab quae quia voluptate aperiam sunt nostrud quis. Qui eiusmod incidunt et est dolorem amet occaecat numquam tempora reprehenderit voluptatem nesciunt ipsum voluptatem illo labore magnam veniam sequi. Quam eiusmod aute ipsa fugit aperiam laborum cupidatat ea beatae vitae eius nisi aliqua mollit in magna nisi eius.
            Commodo id numquam vitae quia adipisci lorem non neque. Laboris quae quasi quasi veniam quaerat et sint magna do quaerat ipsam fugiat mollit laborum in sed duis magni. Duis adipiscing beatae sed commodo ullamco proident qui tempor adipisci. Consequuntur eos quia aperiam proident pariatur aspernatur numquam est ipsum tempor quae inventore occaecat pariatur. Voluptate numquam ullamco nemo do dolore mollit enim magnam quis aspernatur proident quia dolores irure exercitation proident porro.
            """;
        m_textBox.TextChanged += OnTextChanged;
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditor, LevisDocument?>(nameof(Document));

    private void OnTextChanged(object? sender, TextChangedEventArgs eventArgs)
    {
        Document?.Text = m_textBox.Text ?? string.Empty;
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
