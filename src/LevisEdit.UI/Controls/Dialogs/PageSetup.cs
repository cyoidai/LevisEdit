using System.Drawing;
using Avalonia;
using Avalonia.Interactivity;
using LevisEdit.Document;
using LevisEdit.UI.Base;

namespace LevisEdit.UI.Controls.Dialogs;

public partial class PageSetup : DialogBase
{
    public PageSetup()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<PageSetup>(OnDocumentChanged);
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<PageSetup, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);

    private void Ok(object? sender, RoutedEventArgs e)
    {
        Apply();
        Close();
    }

    private void Apply(object? sender, RoutedEventArgs e)
        => Apply();

    private void Apply()
    {
        Document.PageStyle.Color = new LevisColor(Utils.ToDrawingColor(m_pageColor.Color), m_pageColorInvert.IsChecked ?? false);
        Margin margin = new
        (
            top: ToDouble(m_marginTop.Value),
            bottom: ToDouble(m_marginBottom.Value),
            left: ToDouble(m_marginLeft.Value),
            right: ToDouble(m_marginRight.Value)
        );
        Document.PageStyle.Margin = margin;
    }

    private void Close(object? sender, RoutedEventArgs e) => Close();

    private void OnDocumentChanged(AvaloniaObject sender, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.NewValue is LevisDocument document)
        {
            m_marginTop.Value = (decimal)document.PageStyle.Margin.Top;
            m_marginBottom.Value = (decimal)document.PageStyle.Margin.Bottom;
            m_marginLeft.Value = (decimal)document.PageStyle.Margin.Left;
            m_marginRight.Value = (decimal)document.PageStyle.Margin.Right;
        }
    }

    private static double ToDouble(decimal? x)
    {
        if (!x.HasValue)
            throw new ArgumentNullException(nameof(x));
        return (double)x;
    }

    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument? document)
        => document ?? new LevisDocument();

    public LevisDocument Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
