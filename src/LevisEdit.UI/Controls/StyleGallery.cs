using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class StyleGallery : UserControl
{
    public StyleGallery()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StyleGallery, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<StyleGallery, IStyle?>(nameof(SelectedStyle));

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public IStyle? SelectedStyle
    {
        get => GetValue(SelectedStyleProperty);
        set => SetValue(SelectedStyleProperty, value);
    }
}
