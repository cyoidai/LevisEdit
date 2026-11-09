using System;
using System.Text.RegularExpressions;
using System.Timers;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Interactivity;
using Avalonia.Threading;
using LevisEdit.Document;
using LevisEdit.UI.Controls;

namespace LevisEdit.Shell.UI.Controls;

public partial class StatusBar : UserControl
{
    private readonly Timer m_wordCountDebounceTimer;

    public StatusBar()
    {
        InitializeComponent();
        DocumentProperty.Changed.AddClassHandler<StatusBar>(OnDocumentChanged);
        m_wordCountDebounceTimer = new Timer(1000);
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
        = AvaloniaProperty.Register<StatusBar, int>(nameof(WordCount));

    private void SetWordCount()
    {
        if (Document is null)
        {
            WordCount = 0;
            return;
        }
        int words = 0;
        int index = 0;
        const int bufferSize = 1024;
        while (index < Document.Words.Length)
        {
            foreach (IWord word in Document.Words.Slice(index, bufferSize))
                if (word is TextWord textWord)
                    words += Regex.Matches(textWord.Text, @"\b\w+\b").Count;
            index += Math.Min(bufferSize, Document.Words.Length);
        }
        WordCount = words;
    }

    private void OpenDocumentDetails(object? sender, RoutedEventArgs eventArgs)
    {}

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
