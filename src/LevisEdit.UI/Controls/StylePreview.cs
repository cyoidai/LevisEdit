using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using CommunityToolkit.Mvvm.ComponentModel;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StylePreview : UserControl
{
    public StylePreview()
    {
        InitializeComponent();
        StyleProperty.Changed.AddClassHandler<StylePreview>(OnStyleChanged);
    }

    public static readonly StyledProperty<IStyle?> StyleProperty
        = AvaloniaProperty.Register<StylePreview, IStyle?>(nameof(Style));
    public static readonly StyledProperty<string?> TextProperty
        = AvaloniaProperty.Register<StylePreview, string?>(nameof(Text));

    private void Render()
    {
        if (Style is null)
        {
            Content = null;
            return;
        }
        string text = Text is null ? Style.Name : Text;
        if (Style is TextStyle textStyle)
            Content = DocumentRenderer.RenderText(text, textStyle);
        else
            Content = new TextBlock() { Text = text };
    }

    private void OnStylePropertyChanged(object? sender, PropertyChangedEventArgs eventArgs) => Render();

    private void OnStyleChanged(StylePreview control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is ObservableObject style)
            style.PropertyChanged -= OnStylePropertyChanged;
        if (eventArgs.NewValue is TextStyle textStyle)
            textStyle.PropertyChanged += OnStylePropertyChanged;
        Render();
    }

    public IStyle? Style
    {
        get => GetValue(StyleProperty);
        set => SetValue(StyleProperty, value);
    }

    public string? Text
    {
        get => GetValue(TextProperty);
        set => SetValue(TextProperty, value);
    }
}
