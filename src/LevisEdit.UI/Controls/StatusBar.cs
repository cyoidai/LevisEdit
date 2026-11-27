using System.Timers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Dialogs;

namespace LevisEdit.UI.Controls;

public partial class StatusBar : UserControl
{
    private readonly System.Timers.Timer m_wordCountDebounceTimer;

    public StatusBar()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<StatusBar>(OnDocumentChanged);
        m_wordCountDebounceTimer = new System.Timers.Timer(1000);
        m_wordCountDebounceTimer.Elapsed += (object? s, ElapsedEventArgs e) =>
        {
            Dispatcher.UIThread.Post(() =>
            {
                SetWordCount();
            });
        };
    }

    public static readonly StyledProperty<LevisDocument?> DocumentProperty
        = AvaloniaProperty.Register<StatusBar, LevisDocument?>(nameof(Document));
    public static readonly StyledProperty<double> ZoomProperty
        = AvaloniaProperty.Register<StatusBar, double>(nameof(Zoom), 1.0);
    public static readonly StyledProperty<int> WordCountProperty
        = AvaloniaProperty.Register<StatusBar, int>(nameof(WordCount), 0);

    private void SetWordCount()
    {
        if (Document is null)
            WordCount = 0;
        else
            WordCount = Document.WordCount;
    }

    private void OpenDocumentDetails(object? sender, RoutedEventArgs eventArgs)
    {
        if (Document is null)
            return;
        Window? window = TopLevel.GetTopLevel(this) as Window;
        if (window is not null)
        {
            DocumentDetails dialog = new(){ Document = Document };
            dialog.ShowDialog(window);
        }
    }

    private void OnDocumentContentChanged(object? sender, EventArgs eventArgs)
    {
        m_wordCountDebounceTimer.Start();
    }

    private void OnDocumentChanged(StatusBar control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
            oldDocument.ContentChanged -= OnDocumentContentChanged;
        if (eventArgs.NewValue is LevisDocument newDocument)
            newDocument.ContentChanged += OnDocumentContentChanged;
        SetWordCount();
    }

    public LevisDocument? Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public int WordCount
    {
        get => GetValue(WordCountProperty);
        private set => SetValue(WordCountProperty, value);
    }
}
