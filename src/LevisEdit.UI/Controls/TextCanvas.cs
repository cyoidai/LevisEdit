using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using LevisEdit.Document;
using IStyle = LevisEdit.Document.IStyle;
using Avalonia.Input.Platform;
using Avalonia.Threading;

namespace LevisEdit.UI.Controls;

public class TextCanvas : Control
{
    private readonly List<TextLine> _formattedLines = new List<TextLine>();
    private int _caretIndex;
    private double _lastFormatWidth = -1;
    private readonly DispatcherTimer _cursorBlinkTimer;
    private bool _isCursorVisible = true;
    private double? _cursorX;
    private int _selectionAnchor;
    private (int start, int end) SelectionRange =>
        _selectionAnchor <= _caretIndex
            ? (_selectionAnchor, _caretIndex)
            : (_caretIndex, _selectionAnchor);
    private bool HasSelection => _selectionAnchor != _caretIndex;
    private readonly IBrush _selectionBrush =
        new SolidColorBrush(Color.FromArgb(85, 30, 144, 255));

    public TextCanvas()
    {
        Focusable = true;
        ActualThemeVariantChanged += OnThemeChanged;
        DocumentProperty.Changed.AddClassHandler<TextCanvas>(OnDocumentChanged);
        SelectedStyleProperty.Changed.AddClassHandler<TextCanvas>(OnSelectedStyleChanged);
        
        _cursorBlinkTimer = new DispatcherTimer
        {
            Interval = TimeSpan.FromMilliseconds(500)
        };
        _cursorBlinkTimer.Tick += (_, _) =>
        {
            _isCursorVisible = !_isCursorVisible;
            InvalidateVisual();
        };
        GotFocus += (_, _) => { _isCursorVisible = true; _cursorBlinkTimer.Start(); };
        LostFocus += (_, _) => { _cursorBlinkTimer.Stop(); InvalidateVisual(); };
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextCanvas, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);

    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<TextCanvas, IStyle?>(
            nameof(SelectedStyle));

    private void FormatLines(double formatWidth)
    {
        foreach (var line in _formattedLines) line.Dispose();
        _formattedLines.Clear();

        var source = new TextSource(Document.Words, ActualThemeVariant);
        var formatter = TextFormatter.Current;
        var lineSpacingChanges = Document.FindSpacingChanges(1);

        var currentCharacterIndex = 0;
        var totalTextLength = Document.Length;
        var changeCursor = 0;
        
        while (currentCharacterIndex < totalTextLength)
        {
            var firstCharacter = Document.Slice(currentCharacterIndex, 1)[0];
            var (initialSpacing, startFontSize) = firstCharacter.Style is TextStyle style
                ? (style.LineSpacing, style.FontSize)
                : (1.0, 12.0);
            var startingHeight = startFontSize * initialSpacing;
            var line = formatter.FormatLine(
                source,
                currentCharacterIndex,
                formatWidth,
                CreateParagraphProperties(startingHeight)
            )!;
            
            var lineEnd = currentCharacterIndex + line.Length + line.NewLineLength;
            var maxHeight = GetMaxSpacingForLine(currentCharacterIndex, lineEnd, lineSpacingChanges, 
                ref changeCursor ,startingHeight);
            if (maxHeight > startingHeight + + 0.00000001)
            {
                line.Dispose();
                line = formatter.FormatLine(
                    source,
                    currentCharacterIndex,
                    formatWidth,
                    CreateParagraphProperties(maxHeight)
                )!;
                lineEnd = currentCharacterIndex + line.Length + line.NewLineLength;
            }

            _formattedLines.Add(line);
            currentCharacterIndex = lineEnd;
        }
        
        if (totalTextLength > 0)
        {
            var endsWithNewline = false;
            if (Document.Length > 0)
            {
                var end = Document.Slice(Document.Length - 1, 1)[0];
                if (end is TextWord textWord && textWord.Text.EndsWith('\n')) endsWithNewline = true;
            }

            if (endsWithNewline)
            {
                var emptyLine = formatter.FormatLine(
                    source,
                    totalTextLength,
                    formatWidth,
                    CreateParagraphProperties(0)
                )!;
                _formattedLines.Add(emptyLine);
            }
        }

        InvalidateVisual();
    }

    private GenericTextParagraphProperties CreateParagraphProperties(double height)
    {
        return new GenericTextParagraphProperties(
            FlowDirection.LeftToRight,
            textAlignment: Avalonia.Media.TextAlignment.Left,
            firstLineInParagraph: false,
            alwaysCollapsible: false,
            defaultTextRunProperties: new GenericTextRunProperties(new Typeface(FontFamily.Default), 12,
                foregroundBrush: Brushes.Black, backgroundBrush: Brushes.Transparent),
            textWrapping: TextWrapping.Wrap,
            lineHeight: height,
            indent: 0,
            letterSpacing: 0
        );
    }

    private double GetMaxSpacingForLine(int start, int end, List<int> spacingChanges, 
        ref int changeCursor ,double startingHeight)
    {
        var maxHeight = startingHeight;
        while (changeCursor < spacingChanges.Count && spacingChanges[changeCursor] < start) changeCursor++;
        while (changeCursor < spacingChanges.Count && spacingChanges[changeCursor] < end)
        {
            //Maybe consider rewriting to batch the slicing
            var endWord = Document.Slice(spacingChanges[changeCursor], 1)[0];
            var (newSpacing, newFontSize) = endWord.Style is TextStyle style
                ? (style.LineSpacing, style.FontSize)
                : (1, 12.0);
            var candidateHeight =  newSpacing * newFontSize;
            if (maxHeight < candidateHeight)
            {
                maxHeight = candidateHeight;
            }
            changeCursor++;
        }
        return maxHeight;
    }

    public override void Render(DrawingContext context)
    {
        context.FillRectangle(Brushes.Transparent, new Rect(0, 0, Bounds.Width, Bounds.Height));

        double currentY = 0;
        var lineStartTextIndex = 0;
        var caretSize = SelectedStyle is TextStyle selectedStyle ? selectedStyle.FontSize : 16;

        if (_formattedLines.Count == 0)
        {
            DrawCursor(context, 0, currentY + (caretSize * 0.2), caretSize + (caretSize * 0.1));
        }

        var (selectionStart, selectionEnd) = SelectionRange;
        var hasSelection = selectionStart != selectionEnd;
        var lineIndex = 0;
        foreach (var line in _formattedLines)
        {
            var isLastLine = lineIndex == _formattedLines.Count - 1;
            var lineTextEnd = lineStartTextIndex + line.Length;
            var lineFullEnd = lineTextEnd + line.NewLineLength;
            var lineOverlapsSelection = hasSelection && (
                (selectionEnd > lineStartTextIndex && selectionStart < lineFullEnd) ||
                (isLastLine && selectionEnd == lineFullEnd && selectionStart <= lineFullEnd)
            );
            if (lineOverlapsSelection)
            {
                var overlapStart = Math.Max(lineStartTextIndex, selectionStart);
                var overlapEnd = Math.Min(lineFullEnd, selectionEnd);
                if (overlapEnd > overlapStart)
                {
                    var leftX = line.GetDistanceFromCharacterHit(new CharacterHit(overlapStart));
                    var rightX = line.GetDistanceFromCharacterHit(new CharacterHit(overlapEnd));
                    var width = Math.Max(rightX - leftX, 1);

                    context.FillRectangle(
                        _selectionBrush,
                        new Rect(leftX, currentY, width, line.Height));
                }
                if (selectionEnd > lineTextEnd || (line.Length == 0 && selectionEnd >= lineStartTextIndex))
                {
                    double newlineX = line.WidthIncludingTrailingWhitespace;
                    context.FillRectangle(_selectionBrush, new Rect(newlineX, currentY, 5, line.Height));
                }
            }
            line.Draw(context, new Point(0, currentY));
            var isCaretInLine = isLastLine
                ? (_caretIndex >= lineStartTextIndex && _caretIndex <= lineFullEnd)
                : (_caretIndex >= lineStartTextIndex && _caretIndex < lineFullEnd);
            if (IsFocused && isCaretInLine)
            {
                var caretX = line.GetDistanceFromCharacterHit(new CharacterHit(_caretIndex));
                var caretTop = currentY + (line.Baseline - caretSize) + (caretSize * 0.2);
                DrawCursor(context, caretX, caretTop, currentY + line.Baseline + (caretSize * 0.1));
            }

            currentY += line.Height;
            lineStartTextIndex += line.Length + line.NewLineLength;
            lineIndex++;
        }
    }

    private void DrawCursor(DrawingContext context, double caretX,  double caretTop, double caretBottom)
    {
        if (!_isCursorVisible) return;
        
        var caretPen = new Pen(Brushes.Blue, 2.5);
        Point top = new Point(caretX,  caretTop);
        Point bottom = new Point(caretX, caretBottom);

        context.DrawLine(caretPen, top, bottom);
    }

    protected override Size MeasureOverride(Size availableSize)
    {
        double formatWidth = availableSize.Width;
        if (double.IsInfinity(formatWidth) || formatWidth <= 1)
        {
            formatWidth = Bounds.Width > 1 ? Bounds.Width : 720;
        }

        if (_formattedLines.Count == 0 || Math.Abs(_lastFormatWidth - formatWidth) > 0.1)
        {
            _lastFormatWidth = formatWidth;
            FormatLines(formatWidth);
        }

        double totalHeight = 0;
        foreach (TextLine line in _formattedLines)
        {
            totalHeight += line.Height;
        }

        return new Size(availableSize.Width, totalHeight);
    }

    public void ReceivePointer(PointerPressedEventArgs e)
    {
        OnPointerPressed(e);
    }

    private int HitTestDocumentIndex(Point mousePosition)
    {
        var docY = mousePosition.Y;
        double currentY = 0;
        var lineStartTextIndex = 0;

        for (var i = 0; i < _formattedLines.Count; i++)
        {
            var line = _formattedLines[i];
            var lineBottom = currentY + line.Height;

            if (i == 0 && docY < currentY)
            {
                return 0;
            }

            if (i == _formattedLines.Count - 1 && docY > currentY + line.Baseline + 5)
            {
                return Document.Length;
            }
            

            if ((docY >= currentY && docY <= lineBottom) || (i == _formattedLines.Count - 1 &&  docY > currentY))
            {
                var localX = Math.Max(0, mousePosition.X);
                localX = Math.Min(localX, line.WidthIncludingTrailingWhitespace);

                var hit = line.GetCharacterHitFromDistance(localX);
                var newCaretIndex = lineStartTextIndex + (hit.FirstCharacterIndex - lineStartTextIndex) + hit.TrailingLength;
                newCaretIndex = Math.Clamp(newCaretIndex, 0, Document.Length);
                return newCaretIndex;
            }

            currentY += line.Height;
            lineStartTextIndex += line.Length + line.NewLineLength;
        }

        if (_formattedLines.Count > 0)
        {
            var newCaretIndex = Math.Max(0, _caretIndex - 1);
            return newCaretIndex;
        }
        else
        {
            return 0;
        }
    }

    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        var mousePos = e.GetCurrentPoint(this).Position;
        var newCaretIndex = HitTestDocumentIndex(mousePos);
        if (_caretIndex != newCaretIndex)
            SetSelectedStyleToStyleAtCaret();
        _caretIndex = newCaretIndex;
        _selectionAnchor = newCaretIndex;
        _cursorX = null;
        e.Pointer.Capture(this);
        ResetCaretBlink();
        e.Handled = true;
    }

    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!ReferenceEquals(e.Pointer.Captured, this)) return;
        var hitIndex = HitTestDocumentIndex(e.GetCurrentPoint(this).Position);
        if (_caretIndex == hitIndex) return;
        _caretIndex = hitIndex;
        _cursorX = null;
        SetSelectedStyleToStyleAtCaret();
        ResetCaretBlink();
    }

    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if(!ReferenceEquals(e.Pointer.Captured, this)) return;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    private void ClearSelection()
    {
        _selectionAnchor = _caretIndex;
    }

    private void SetSelectedStyleToStyleAtCaret()
    {
        if (Document.IsEmpty) return;
        var probe = Math.Max(0, _caretIndex - 1);
        probe = Math.Min(probe, Document.Length - 1);
        var slice = Document.Slice(probe, 1);
        if (slice.Count > 0)
            SelectedStyle = slice[0].Style;
    }

    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (string.IsNullOrEmpty(e.Text)) return;
        if (InsertText(e.Text))
            e.Handled = true;
    }

    private bool InsertText(string text)
    {
        if (SelectedStyle is TextStyle or null)
        {
            Document.Insert(_caretIndex, new TextWord(text, (TextStyle?)SelectedStyle));
        }
        else
        {
            var dialog = MessageDialog.Warning("Attempting to put non-text style onto text.");
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null } desktop)
            {
                _ = dialog.ShowDialog(desktop.MainWindow);
            }
            return false;
        }
        if (HasSelection)
        {
            OnBackspace();
        }
        _caretIndex += text.Length;
        _cursorX = null;
        ClearSelection();
        _lastFormatWidth = -1;
        InvalidateMeasure();
        ResetCaretBlink();
        return true;
    }


    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.KeyModifiers == KeyModifiers.Control)
        {
            switch (e.Key)
            {
            case Key.X:
                Cut();
                _cursorX = null;
                goto handled;
            case Key.C:
                Copy();
                _cursorX = null;
                goto handled;
            case Key.V:
                Paste();
                _cursorX = null;
                goto handled;
            }
        }

        if (e.KeyModifiers == KeyModifiers.Shift)
        {
            switch (e.Key)
            {
                case Key.Home:
                    OnHome(true);
                    _cursorX = null;
                    goto handled;
                case Key.End:
                    OnEnd(true);
                    _cursorX = null;
                    goto handled;
                case Key.PageUp:
                    MoveToPreviousParagraph(true);
                    _cursorX = null;
                    goto handled;
                case Key.PageDown:
                    MoveToNextParagraph(true);
                    _cursorX = null;
                    goto handled;
                case Key.Left:
                    _caretIndex = Math.Max(0, _caretIndex - 1);
                    SetSelectedStyleToStyleAtCaret();
                    _cursorX = null;
                    goto handled;
                case Key.Right:
                    _caretIndex = Math.Min(Document.Length, _caretIndex + 1);
                    SetSelectedStyleToStyleAtCaret();
                    _cursorX = null;
                    goto handled;
                case Key.Up:
                    OnCursorMoveVertical(-1, true);
                    goto handled;
                case Key.Down:
                    OnCursorMoveVertical(1, true);
                    goto  handled;
            }
        }
        switch (e.Key)
        {
            case Key.Left:
                _caretIndex = Math.Max(0, _caretIndex - 1);
                ClearSelection();
                SetSelectedStyleToStyleAtCaret();
                _cursorX = null;
                goto handled;
            case Key.Right:
                _caretIndex = Math.Min(Document.Length, _caretIndex + 1);
                ClearSelection();
                SetSelectedStyleToStyleAtCaret();
                _cursorX = null;
                goto handled;
            case Key.Up:
                OnCursorMoveVertical(-1);
                goto handled;
            case Key.Down:
                OnCursorMoveVertical(1);
                goto  handled;
            case Key.Back:
                OnBackspace();
                _cursorX = null;
                goto handled;
            case Key.Delete:
                OnDelete();
                _cursorX = null;
                goto handled;
            case Key.Enter:
                InsertText("\n");
                goto handled;
            case Key.Tab:
                InsertText("    ");
                goto handled;
            case Key.Home:
                OnHome();
                _cursorX = null;
                goto handled;
            case Key.End:
                OnEnd();
                _cursorX = null;
                goto handled;
            case Key.PageUp:
                MoveToPreviousParagraph();
                _cursorX = null;
                goto handled;
            case Key.PageDown:
                MoveToNextParagraph();
                _cursorX = null;
                goto handled;
        }
        base.OnKeyDown(e);
        return;
    handled:
        e.Handled = true;
        ResetCaretBlink();
    }

    private void OnBackspace()
    {
        if (HasSelection)
        {
            var (start, end) = SelectionRange;
            Document.Remove(start, end - start);
            _caretIndex = start;
            ClearSelection();
            SetSelectedStyleToStyleAtCaret();
        }
        else if (_caretIndex > 0)
        {
            Document.Remove(_caretIndex - 1);
            --_caretIndex;
            ClearSelection();
            SetSelectedStyleToStyleAtCaret();
        }

        if (SelectedStyle is not null)
        {
            Document.CheckStyleNotInUse(SelectedStyle);
        }
    }

    private void OnDelete()
    {
        if (HasSelection)
        {
            var (start, end) = SelectionRange;
            Document.Remove(start, end - start);
            _caretIndex = start;
            ClearSelection();
            SetSelectedStyleToStyleAtCaret();
        }
        else if (_caretIndex < Document.Length)
        {
            Document.Remove(_caretIndex);
            ClearSelection();
        }
    }

    private void OnCursorMoveVertical(int direction, bool shiftPressed = false) //1 for down, -1 for up
    {
        var currentLineIndex = GetCurrentLineIndex();
        var targetLineIndex = currentLineIndex + direction;
        if (targetLineIndex < 0 || targetLineIndex >= _formattedLines.Count) return;
        var currentLine = _formattedLines[currentLineIndex];
        var targetLine = _formattedLines[targetLineIndex];
        if (_cursorX is null)
        {
            var currentHit = new CharacterHit(_caretIndex);
            _cursorX = currentLine.GetDistanceFromCharacterHit(currentHit);
        }
        var targetHit = targetLine.GetCharacterHitFromDistance(_cursorX.Value);
        var newCaretIndex = targetHit.FirstCharacterIndex + targetHit.TrailingLength;
        var maxLineIndex = targetLine.FirstTextSourceIndex + targetLine.Length - targetLine.NewLineLength;
        _caretIndex = Math.Min(newCaretIndex, maxLineIndex);
        if(!shiftPressed) ClearSelection();
        SetSelectedStyleToStyleAtCaret();
    }
    
    private void OnHome(bool shiftPressed = false)
    {
        var currentIndex = 0;
        foreach (var line in  _formattedLines)
        {
            if (_caretIndex >= currentIndex && _caretIndex < (currentIndex + line.Length))
            {
                _caretIndex = currentIndex;
                SetSelectedStyleToStyleAtCaret();
                if(!shiftPressed) ClearSelection();
                return;
            }
            currentIndex += line.Length + line.NewLineLength;
        }
        if(!shiftPressed) ClearSelection();
    }

    private void OnEnd(bool shiftPressed = false)
    {
        var currentIndex = 0;
        foreach(var line in  _formattedLines)
        {
            if (_caretIndex >= currentIndex && _caretIndex < (currentIndex + line.Length))
            {
                _caretIndex = currentIndex +  line.Length;
                SetSelectedStyleToStyleAtCaret();
                if(!shiftPressed) ClearSelection();
                return;
            }
            currentIndex += line.Length + line.NewLineLength;
        }
        if(!shiftPressed) ClearSelection();

    }

    private void MoveToNextParagraph(bool shiftPressed = false)
    {
        if (_formattedLines.Count == 0) return;

        var currentLineIndex = GetCurrentLineIndex();
        if (currentLineIndex == _formattedLines.Count - 1)
        {
            _caretIndex = Document.Length;
            if(!shiftPressed) ClearSelection();
            return;
        }
        var targetLineIndex = _formattedLines.Count - 1;
        var foundBlankLine = false;
        for (var i = currentLineIndex; i < _formattedLines.Count; i++)
        {
            if (IsBlankLine(_formattedLines[i]))
            {
                foundBlankLine = true;
            }else if (foundBlankLine)
            {
                targetLineIndex = i;
                break;
            }
        }
        _caretIndex = GetIndexInLine(targetLineIndex, 0);
        SetSelectedStyleToStyleAtCaret();
        if(!shiftPressed) ClearSelection();
    }

    private void MoveToPreviousParagraph(bool shiftPressed = false)
    {
        if (_formattedLines.Count == 0) return;
        
        var currentLineIndex = GetCurrentLineIndex();
        if (currentLineIndex == 0)
        {
            _caretIndex = 0;
            if(!shiftPressed) ClearSelection();
            return;
        }
        var targetLineIndex = 0;
        var foundBlankLine =  false;
        for (var i =  currentLineIndex; i >= 0; i--)
        {
            if (IsBlankLine(_formattedLines[i]))
            {
                foundBlankLine = true;
            }else if (foundBlankLine)
            {
                targetLineIndex = i;
                break;
            }
        }
        _caretIndex = GetIndexInLine(targetLineIndex, _formattedLines[targetLineIndex].Length - 1);
        SetSelectedStyleToStyleAtCaret();
        if(!shiftPressed) ClearSelection();
    }

    private bool IsBlankLine(TextLine line)
    {
        if (line.Length <= 1) return true;
        return false;
    }

    private int GetCurrentLineIndex()
    {
        var currentIndex = 0;
        for (int i = 0; i < _formattedLines.Count; i++)
        {
            var line = _formattedLines[i];
            var lineEnd = currentIndex + line.Length + line.NewLineLength;
        
            bool isLastLine = i == _formattedLines.Count - 1;
            bool isCaretInLine = isLastLine
                ? (_caretIndex >= currentIndex && _caretIndex <= lineEnd)
                : (_caretIndex >= currentIndex && _caretIndex < lineEnd);
            
            if (isCaretInLine)
            {
                return i;
            }
            currentIndex = lineEnd;
        }

        return 0;
    }

    private int GetIndexInLine(int targetLineIndex, int position)
    {
        var currentIndex = 0;
        for (var i = 0; i < targetLineIndex; i++)
        {
            currentIndex += _formattedLines[i].Length + _formattedLines[i].NewLineLength;
        }

        return currentIndex + position;
    }

    public void Cut()
    {
        if (!HasSelection) return;
        var (start, end) = SelectionRange;
        Copy();
        Document.Remove(start, end - start);
        _caretIndex = start;
        ClearSelection();
        SetSelectedStyleToStyleAtCaret();
    }

    public void Copy()
    {
        if (!HasSelection) return;
        var(start, end) = SelectionRange;
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        var words = Document.Slice(start, end-start);
        var text = string.Empty;
        foreach (var word in words)
        {
            if (word is TextWord textWord)
                text += textWord.Text;
            else
                text += ' ';
        }
        clipboard.SetTextAsync(text);
    }

    public void Paste()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        var text = clipboard.TryGetTextAsync().Result;
        if (text is not null)
            InsertText(text);
    }
    
    private void ResetCaretBlink()
    {
        _isCursorVisible = true;
        _cursorBlinkTimer.Stop();
        _cursorBlinkTimer.Start();
        InvalidateVisual();
    }

    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument? document)
        => document ?? new LevisDocument();

    private void OnDocumentContentChanged(object? sender, EventArgs eventArgs)
    {
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void OnDocumentStyleModified(object? sender, IStyle style)
    {
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void OnDocumentChanged(TextCanvas control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.OldValue is LevisDocument oldDocument)
        {
            oldDocument.ContentChanged -= OnDocumentContentChanged;
            oldDocument.StyleModified -= OnDocumentStyleModified;
        }
        if (eventArgs.NewValue is LevisDocument newDocument)
        {
            newDocument.ContentChanged += OnDocumentContentChanged;
            newDocument.StyleModified += OnDocumentStyleModified;
            _caretIndex = Math.Clamp(_caretIndex, 0, newDocument.Length);
            ClearSelection();
        }
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void OnThemeChanged(object? sender, EventArgs e)
    {
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void OnSelectedStyleChanged(TextCanvas control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        Focus();
        InvalidateMeasure();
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

    private double VerticalScrollOffset
    {
        get
        {
            var scrollViewer = this.FindAncestorOfType<ScrollViewer>();
            return scrollViewer?.Offset.Y ?? 0;
        }
    }
}
