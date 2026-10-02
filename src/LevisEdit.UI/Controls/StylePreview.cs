using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StylePreview : UserControl
{
    public StylePreview()
    {
        InitializeComponent();
        StyleProperty.Changed.AddClassHandler<StylePreview>((control, args) => OnTextStyleChanged());
    }

    public static readonly StyledProperty<IStyle?> StyleProperty
        = AvaloniaProperty.Register<StylePreview, IStyle?>(
            nameof(Style));

    private void OnTextStyleChanged()
    {
        if (Style is null)
            Content = null;
        else if (Style is TextStyle textStyle)
            Content = DocumentRenderer.RenderText(Style.Name, textStyle);
        else
            Content = new TextBlock(){ Text = Style.Name };
    }

    public IStyle? Style
    {
        get => GetValue(StyleProperty);
        set => SetValue(StyleProperty, value);
    }
}
