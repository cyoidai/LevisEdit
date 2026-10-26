using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public class TextCanvas : Control
{
    private TextStyle _defaultTextStyle = new TextStyle("default");
    private List<TextLine> _formattedLines = new List<TextLine>();
    private int _caretIndex = 0;

    public TextCanvas()
    {
        Focusable = true;
        DocumentProperty.Changed.AddClassHandler<TextCanvas>(OnDocumentChanged);
        BoundsProperty.Changed.AddClassHandler<TextCanvas>((c, e) => FormatLines());
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextCanvas, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);

    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<TextCanvas, IStyle?>(
            nameof(SelectedStyle));

    private void FormatLines()
    {
        foreach (var line in _formattedLines) line.Dispose();
        _formattedLines.Clear();

        double maxWidth = Math.Max(Bounds.Width, 10);
        var source = new TextSource(Document.Words);
        var formatter = TextFormatter.Current;

        int currentCharacterIndex = 0;
        double paragraphWidth = maxWidth;

        int totalTextLength = Document.Words.Length;
        while (currentCharacterIndex < totalTextLength)
        {
            TextLine line = formatter.FormatLine(
                source,
                currentCharacterIndex,
                paragraphWidth,
                new GenericTextParagraphProperties(
                    FlowDirection.LeftToRight,
                    textAlignment:  TextAlignment.Left,
                    firstLineInParagraph: false,
                    alwaysCollapsible: false,
                    defaultTextRunProperties: new GenericTextRunProperties(new Typeface(FontFamily.Default), 16, foregroundBrush: Brushes.Black, backgroundBrush: Brushes.Transparent),
                    textWrapping: TextWrapping.Wrap,
                    lineHeight: 10,
                    indent: 0,
                    letterSpacing: 0
                )
            )!;

            _formattedLines.Add(line);
            currentCharacterIndex += line.Length;
        }

        InvalidateVisual();
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(0, 0, Bounds.Width, Bounds.Height));
        double currentY = 0;
        int lineStartTextIndex = 0;

        foreach (var line in _formattedLines)
        {
            line.Draw(context, new Point(0, currentY));
            int lineEndTextIndex = lineStartTextIndex + line.Length;
            if (IsFocused && _caretIndex >= lineStartTextIndex && _caretIndex <= lineEndTextIndex)
            {
                int relativeIndex = _caretIndex - lineStartTextIndex;
                
                double caretX = line.GetDistanceFromCharacterHit(new CharacterHit(relativeIndex, 0));
                
                var caretRect = new Rect(caretX, currentY, 2, line.Height);
                context.DrawRectangle(Brushes.Blue, null, caretRect);
            }
            
            currentY += line.Height;
            lineStartTextIndex += line.Length;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        var mousePos = e.GetCurrentPoint(this).Position;
        double currentY = 0;
        int lineStartTextIndex = 0;

        foreach (var line in _formattedLines)
        {
            double lineBottom = currentY + line.Height;
            if (mousePos.Y >= currentY && mousePos.Y <= lineBottom)
            {
                CharacterHit hit = line.GetCharacterHitFromDistance(mousePos.X);
                _caretIndex = lineStartTextIndex + hit.FirstCharacterIndex + hit.TrailingLength;
                _caretIndex = Math.Min(_caretIndex, Document.Words.Length);
                InvalidateVisual();
                e.Handled = true;
                return;
            }

            currentY += line.Height;
            lineStartTextIndex += line.Length;
        }
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (string.IsNullOrEmpty(e.Text)) return;
        int currentGlobalIndex = 0;
        
        var word = Document.Words.First();
        if (word != null)
        {
            for (int i = 0; i < Document.Words.Count; i++)
            {
                int wordEndIndex = currentGlobalIndex + word.Value.Length;
                if (word.Value is TextWord textWord)
                {
                    if ((_caretIndex >= currentGlobalIndex && _caretIndex < wordEndIndex) ||
                        (_caretIndex == wordEndIndex && i == Document.Words.Count - 1))
                    {
                        int localIndex = _caretIndex - currentGlobalIndex;
                        textWord.Text = textWord.Text.Insert(localIndex, e.Text);
                        _caretIndex += e.Text.Length;
                        break;
                    }
                }
                else
                {
                    throw new NotImplementedException();
                }
                word = word.Next;
                currentGlobalIndex = wordEndIndex;
            }
        }
        else
        {
            Document.Words.Add(new TextWord(e.Text, _defaultTextStyle));
            _caretIndex += e.Text.Length;
        }

        if (SelectedStyle is null)
        {
            Document.Words.Insert(_caretIndex - 1, new TextWord(e.Text, _defaultTextStyle));
        } 
        else if (SelectedStyle is TextStyle)
        {
            Document.Words.Insert(_caretIndex - 1, new TextWord(e.Text, (TextStyle)SelectedStyle));
        }
        else
        {
            MessageDialog dialog = MessageDialog.Warning("Attempting to put non-text style onto text.");
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime desktop)
                if (desktop.MainWindow is not null)
                    _ = dialog.ShowDialog(desktop.MainWindow);
            return;
        }
        e.Handled = true;
    }

    
    protected override void OnKeyDown(KeyEventArgs e)
    {
        base.OnKeyDown(e);
        bool handled = true;

        switch (e.Key)
        {
            case Key.Left:
                
                _caretIndex = Math.Max(0, _caretIndex - 1);
                break;

            case Key.Right:
                
                _caretIndex = Math.Min(Document.Words.Length, _caretIndex + 1);
                break;

            case Key.Back: 
                OnBackspace();
                break;

            default:
                handled = false;
                break;
        }

        if (handled)
        {
            InvalidateVisual();
            e.Handled = true;
        }
    }

    private void OnBackspace()
    {
        if (_caretIndex > 0)
        {
            int currentGlobalIndex = 0;
            IWord word = Document.Words.First().Value;
            if (word == null)
            {
                word = new TextWord("", _defaultTextStyle);
            }
            for (int i = 0; i < Document.Words.Count; i++)
            {
                int wordEndIndex = currentGlobalIndex + word.Length;
                if (word is TextWord textWord)
                {
                    if (_caretIndex - 1 >= currentGlobalIndex && _caretIndex - 1 < wordEndIndex)
                    {
                        int localIndexToDelete = (_caretIndex - 1) - currentGlobalIndex;
                        textWord.Text = textWord.Text.Remove(localIndexToDelete, 1);
                        _caretIndex--;
                        break;
                    }
                }
                else
                {
                    throw new NotImplementedException();
                }

                currentGlobalIndex = wordEndIndex;
            }
            FormatLines();
        }
    }

    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument document)
        => document ?? new LevisDocument();

    private void OnDocumentContentChanged(object? sender, EventArgs eventArgs)
        => FormatLines();

    private void OnDocumentChanged(TextCanvas control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
            oldDocument.ContentChanged += OnDocumentContentChanged;
        if (eventArgs.NewValue is LevisDocument newDocument)
            newDocument.ContentChanged += OnDocumentContentChanged;
        FormatLines();
    }

    public LevisDocument Document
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
