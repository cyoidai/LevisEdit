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
        m_statusBar.GetObservable(StatusBar.ZoomProperty).Subscribe(OnStatusBarZoomChanged);
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditor, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<double> ZoomProperty
        = AvaloniaProperty.Register<DocumentEditor, double>(nameof(Zoom), 1.0);

    private void OnStatusBarZoomChanged(int zoom)
    {
        Zoom = (double)zoom / 100;
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        private set => SetValue(ZoomProperty, value);
    }
}
