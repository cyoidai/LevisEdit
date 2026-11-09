using System;
using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.Shell.UI.Controls;

public partial class DocumentEditor : UserControl
{
    public DocumentEditor()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditor, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<DocumentEditor, IStyle?>(nameof(SelectedStyleProperty));
    public static readonly StyledProperty<double> ZoomProperty
        = AvaloniaProperty.Register<DocumentEditor, double>(
            nameof(Zoom), 1.0, coerce: CoerceZoom);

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

    private static double CoerceZoom(AvaloniaObject control, double zoom)
    {
        return Math.Clamp(zoom, 0.10, 5.00);
    }

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }
}
