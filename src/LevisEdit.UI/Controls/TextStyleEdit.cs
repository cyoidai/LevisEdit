using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class TextStyleEdit : UserControl
{
    public TextStyleEdit()
    {
        InitializeComponent();
        TextStyleProperty.Changed.AddClassHandler<TextStyleEdit>(OnTextStyleChanged);
    }

    public static readonly StyledProperty<TextStyle> TextStyleProperty
        = AvaloniaProperty.Register<TextStyleEdit, TextStyle>(nameof(TextStyle));

    public void OnTextStyleChanged(TextStyleEdit control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.NewValue is null)
        {
            TextStyle = new TextStyle("");
            return;
        }
    }

    public TextStyle TextStyle
    {
        get => GetValue(TextStyleProperty);
        set => SetValue(TextStyleProperty, value);
    }
}
