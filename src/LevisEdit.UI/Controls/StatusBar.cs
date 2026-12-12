using System.Timers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LevisEdit.Document;
using LevisEdit.UI.Base;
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
        m_wordCountDebounceTimer.Elapsed += OnWordCountDebounceTimerElapsed;
        TextSelectionStateProperty.Changed.AddClassHandler<StatusBar>(OnTextSelectionStateChanged);
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<StatusBar, LevisDocument>(nameof(Document), coerce: CoerceDocument);
    public static readonly StyledProperty<double> ZoomProperty
        = AvaloniaProperty.Register<StatusBar, double>(nameof(Zoom), 1.0);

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

    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument? document)
        => document ?? new LevisDocument();

    public LevisDocument Document
    {
        get => GetValue(DocumentProperty);
        set => SetValue(DocumentProperty, value);
    }

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

#region WORD_COUNTER

    public static readonly StyledProperty<TextSelectionState> TextSelectionStateProperty
        = AvaloniaProperty.Register<StatusBar, TextSelectionState>(nameof(TextSelectionState));

    private void SetWordCount()
    {
        int wordCount = Document.WordCount;
        if (TextSelectionState.HasSelection)
        {
            int start = TextSelectionState.NormalizedStart;
            int end = TextSelectionState.NormalizedEnd;
            int selectedWordCount = Document.GetWordCount(start, end - start);
            m_wordCountText.Text = $"{selectedWordCount} of {wordCount} words";
        }
        else
        {
            m_wordCountText.Text = $"{wordCount} words";
        }
    }

    private void OnWordCountDebounceTimerElapsed(object? sender, ElapsedEventArgs e)
        => Dispatcher.UIThread.Post(SetWordCount);

    private void OnTextSelectionStateChanged(StatusBar control, AvaloniaPropertyChangedEventArgs args)
        => SetWordCount();

    public TextSelectionState TextSelectionState
    {
        get => GetValue(TextSelectionStateProperty);
        set => SetValue(TextSelectionStateProperty, value);
    }

#endregion WORD_COUNTER
}
