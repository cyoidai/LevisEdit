using Avalonia;
using Avalonia.Controls;
using LevisEdit.Document;

namespace LevisEdit.Shell.UI.Controls;

public partial class StatusBar : UserControl
{
    public StatusBar()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StatusBar, LevisDocument?>(nameof(Document));

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }
}
