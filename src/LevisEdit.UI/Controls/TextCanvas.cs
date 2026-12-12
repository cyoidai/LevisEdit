using System.IO.Compression;
using System.ComponentModel;
using Avalonia;
using Avalonia.Input;
using Avalonia.Controls;
using Avalonia.Controls.ApplicationLifetimes;
using Avalonia.Media;
using Avalonia.Media.Imaging;
using Avalonia.Media.TextFormatting;
using Avalonia.VisualTree;
using Avalonia.Input.Platform;
using Avalonia.Platform.Storage;
using Avalonia.Threading;
using LevisEdit.Document;
using IStyle = LevisEdit.Document.IStyle;
using LevisEdit.UI.Base;
using LevisEdit.UI.Controls.Dialogs;
using LevisEdit.UI.Mvvm;

namespace LevisEdit.UI.Controls;

public class TextCanvas : Control
{
    private readonly List<TextLine> _formattedLines = new();
    private int _caretIndex;
    private bool _preferEndOfLine;
    private double _lastFormatWidth = -1;
    private readonly DispatcherTimer _cursorBlinkTimer;
    private bool _isCursorVisible = true;
    private double? _cursorX;
    private int _selectionAnchor;
    private int _nextMatchIndex;
    private (int start, int end) SelectionRange =>
        _selectionAnchor <= _caretIndex
            ? (_selectionAnchor, _caretIndex)
            : (_caretIndex, _selectionAnchor);
    public bool HasSelection => _selectionAnchor != _caretIndex;
    private readonly IBrush _selectionBrush =
        new SolidColorBrush(Color.FromArgb(85, 30, 144, 255));
    private IBrush CaretBrush => new SolidColorBrush(Utils.ToAvaloniaColor
        (new LevisColor(255, 0, 0, 0, true), ActualThemeVariant));
    private readonly IBrush _selectedMatchBrush =
        new SolidColorBrush(Color.FromArgb(125, 30, 50, 255));
    private readonly List<int> _cachedSpacingChanges = new();
    private bool _dirtySpacing;
    private bool _isUpdatingSelectedStyle;
    private CopiedWords? _copiedWords;
    private const double LineHeightEpsilon = 1e-8;

    public TextCanvas()
    {
        _dirtySpacing = true;
        Focusable = true;
        ActualThemeVariantChanged += OnThemeChanged;
        DocumentProperty.Changed.AddClassHandler<TextCanvas>(OnDocumentChanged);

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
        FoundMatchesProperty.Changed.AddClassHandler<TextCanvas>(OnFoundMatchesChanged);
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<TextCanvas, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);

    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<TextCanvas, IStyle?>(
            nameof(SelectedStyle));

    #region RENDER_PIPELINE
    /// <summary>
    /// Formats lines of text with TextLines created from
    /// TextSource, is responsible for line spacing.
    /// </summary>
    /// <param name="formatWidth">Width on canvas that can be used for formatting</param>
    private void FormatLines(double formatWidth)
    {
        foreach (var line in _formattedLines) line.Dispose();
        _formattedLines.Clear();

        var source = new TextSource(Document.Words, ActualThemeVariant);
        var formatter = TextFormatter.Current;
        var lineSpacingChanges = FindSpacingChanges(1);

        var currentCharacterIndex = 0;
        var totalTextLength = Document.Length;
        var currentTextAlignment = LevisEdit.Document.TextAlignment.Left;
        var changeCursor = 0;

        while (currentCharacterIndex < totalTextLength)
        {
            var firstCharacter = Document.Slice(currentCharacterIndex, 1)[0];
            var (initialSpacing, startFontSize, alignment) = firstCharacter.Style is TextStyle style
                ? (style.LineSpacing, style.FontSize, style.TextAlignment)
                : (1.0, 12.0, LevisEdit.Document.TextAlignment.Left);
            var startingHeight = startFontSize * initialSpacing;
            var newTextAlignment = _formattedLines.Count == 0 || !(_formattedLines[^1].TextLineBreak?.IsSplit ?? false)
                ? alignment
                : currentTextAlignment;
            var line = formatter.FormatLine(
                source,
                currentCharacterIndex,
                formatWidth,
                CreateParagraphProperties(startingHeight, newTextAlignment)
            )!;

            var lineEnd = currentCharacterIndex + line.Length + line.NewLineLength;
            var maxHeight =
                GetMaxSpacingForLine(line, currentCharacterIndex, lineEnd, lineSpacingChanges, startingHeight);
            if (maxHeight > startingHeight + 0.00000001)
            {
                line.Dispose();
                line = formatter.FormatLine(
                    source,
                    currentCharacterIndex,
                    formatWidth,
                    CreateParagraphProperties(maxHeight, newTextAlignment)
                )!;
                lineEnd = currentCharacterIndex + line.Length + line.NewLineLength;
            }

            _formattedLines.Add(line);
            currentCharacterIndex = lineEnd;
            currentTextAlignment = newTextAlignment;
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
                    CreateParagraphProperties(0, LevisEdit.Document.TextAlignment.Left)
                )!;
                _formattedLines.Add(emptyLine);
            }
        }

        InvalidateVisual();
    }

    /// <summary>
    /// Creates paragraph properties for a given line
    /// </summary>
    /// <param name="height">The max height for this line</param>
    /// <param name="alignment">The alignment of this line</param>
    /// <returns></returns>
    private static GenericTextParagraphProperties CreateParagraphProperties(double height, Document.TextAlignment alignment)
    {
        return new GenericTextParagraphProperties(
            FlowDirection.LeftToRight,
            textAlignment: Utils.ToAvaloniaTextAlignment(alignment),
            firstLineInParagraph: false,
            alwaysCollapsible: false,
            defaultTextRunProperties: new GenericTextRunProperties(new Typeface(FontFamily.Default),
                foregroundBrush: Brushes.Black, backgroundBrush: Brushes.Transparent),
            textWrapping: TextWrapping.Wrap,
            lineHeight: height,
            indent: 0,
            letterSpacing: 0
        );
    }

    /// <summary>
    /// Finds the indices where two styles with different
    /// Line spacings meet
    /// </summary>
    /// <param name="defaultSpacing"></param>
    /// <returns>A list of spacing changes for caching</returns>
    /// <exception cref="NotImplementedException"></exception>
    private List<int> FindSpacingChanges(double defaultSpacing)
    {
        if (!_dirtySpacing)
            return _cachedSpacingChanges;

        _cachedSpacingChanges.Clear();
        var currentIndex = 0;
        var currentLineHeight = 0.0;

        foreach (var word in Document.Words)
        {
            var newLineHeight = GetWordLineHeight(word, defaultSpacing);

            if (Math.Abs(newLineHeight - currentLineHeight) > LineHeightEpsilon)
            {
                _cachedSpacingChanges.Add(currentIndex);
                currentLineHeight = newLineHeight;
            }

            currentIndex += word.Length;
        }

        _dirtySpacing = false;
        return _cachedSpacingChanges;
    }

    private static double GetWordLineHeight(IWord word, double defaultSpacing) => word switch
    {
        TextWord textWord => textWord.Style is { } style
            ? style.LineSpacing * style.FontSize
            : defaultSpacing * 12.0,

        ImageWord imageWord => imageWord.Style.Height + (imageWord.Style.OutlineWidth * 2.0),

        TemporaryImageWord temporaryImageWord =>
            temporaryImageWord.Style.Height + (temporaryImageWord.Style.OutlineWidth * 2.0),

        _ => throw new NotImplementedException($"Unsupported word type: {word.GetType().Name}")
    };

    private static double GetMaxSpacingForLine(
        TextLine line,
        int lineStartIndex,
        int lineEndIndex,
        List<int> spacingChanges,
        double startingHeight)
    {
        var maxHeight = startingHeight;
        var idx = spacingChanges.BinarySearch(lineStartIndex);
        if (idx < 0) idx = ~idx;
        var runStart = lineStartIndex;
        foreach (var run in line.TextRuns)
        {
            var runEnd = runStart + run.Length;
            if (runEnd > lineStartIndex && runStart < lineEndIndex)
            {
                var candidateHeight = run switch
                {
                    ImageTextRun imageRun => imageRun.Style.Height + (imageRun.Style.OutlineWidth * 2.0),
                    { Properties: IStyledRunProperties { Style: TextStyle textStyle } } =>
                        textStyle.LineSpacing * textStyle.FontSize,
                    // Default line spacing (1.15) and font size (12.0) fallback
                    _ => 1.15 * 12.0
                };
                if (maxHeight < candidateHeight)
                {
                    maxHeight = candidateHeight;
                }
            }
            runStart = runEnd;
        }

        return maxHeight;
    }

    /// <summary>
    /// Renders the text canvas, including text,
    /// selection boxes and the caret.
    /// </summary>
    /// <param name="context">Context for drawing</param>
    public override void Render(DrawingContext context)
{
    double currentY = 0;
    var lineStartTextIndex = 0;
    var caretSize = SelectedStyle is TextStyle selectedStyle ? selectedStyle.FontSize : 16;
    _nextMatchIndex = 0;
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

        // 1. Image outlines & find matches
        var runStartIndex = lineStartTextIndex;
        foreach (var run in line.TextRuns)
        {
            if (run is ImageTextRun imageRun && imageRun.Style.OutlineWidth > 0)
            {
                var imageStyle = imageRun.Style;
                var strokeWidth =  imageStyle.OutlineWidth;
                var halfStroke = strokeWidth * 0.5;
                var runEndIndex = runStartIndex + run.Length;
                var runStartX = line.GetDistanceFromCharacterHit(new CharacterHit(runStartIndex));
                var runTopY = currentY + Math.Max(0, (line.Height - imageRun.Size.Height) * 0.5);
                var imageX = runStartX + strokeWidth;
                var imageY = runTopY + strokeWidth;
                var outlineRect = new Rect(imageX - halfStroke, imageY - halfStroke,
                    imageStyle.Width + strokeWidth, imageStyle.Height + strokeWidth);
                var outlineColor = Utils.ToAvaloniaColor(imageStyle.OutlineColor, ActualThemeVariant);
                var pen = new Pen(new SolidColorBrush(outlineColor), strokeWidth);
                context.DrawRectangle(null, pen, outlineRect);
            }

            runStartIndex += run.Length;
        }
        DrawFindMatchesOnLine(context, line, lineStartTextIndex, lineFullEnd, currentY);
        // 2. Line content (text runs + image runs)
        line.Draw(context, new Point(0, currentY));
        // 3. Selection highlight rendered last over the line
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
                var newlineX = line.WidthIncludingTrailingWhitespace;
                context.FillRectangle(_selectionBrush, new Rect(newlineX, currentY, 5, line.Height));
            }
        }
        // 4. Caret
        var isEmpty = IsBlankLine(line);
        var isSoftWrappedEnd = !isLastLine && !isEmpty && line.NewLineLength == 0 && _caretIndex == lineTextEnd;
        var isAtLineStart = _caretIndex == lineStartTextIndex;
        var claimsStart = isAtLineStart && (lineStartTextIndex == 0 || !_preferEndOfLine);

        var isCaretInLine = isLastLine
            ? (claimsStart || (_caretIndex > lineStartTextIndex && _caretIndex <= lineFullEnd))
            : (isSoftWrappedEnd && _preferEndOfLine) ||
              claimsStart ||
              (_caretIndex > lineStartTextIndex && _caretIndex < lineFullEnd);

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

#region FIND_AND_REPLACE

    public static readonly StyledProperty<FindMatchState> FoundMatchesProperty
        = AvaloniaProperty.Register<TextCanvas, FindMatchState>(
            nameof(FoundMatches), coerce: CoerceFoundMatches);

    /// <summary>
    /// Draw matches onto a line
    /// </summary>
    /// <param name="context">The drawing context that is drawn to</param>
    /// <param name="line">The line we're checking for a match in</param>
    /// <param name="lineStartTextIndex">Start of text on this line</param>
    /// <param name="lineFullEnd">End of line including whitespace</param>
    /// <param name="currentY">Y position used to draw match highlight</param>
    private void DrawFindMatchesOnLine(DrawingContext context, TextLine line, int lineStartTextIndex, int lineFullEnd,
        double currentY)
    {
        var spans = FoundMatches.Spans;
        if (spans.Count == 0 || _nextMatchIndex >= spans.Count) return;
        while (_nextMatchIndex < spans.Count && spans[_nextMatchIndex].EndIndex <= lineStartTextIndex) _nextMatchIndex++;
        for (var i = _nextMatchIndex; i < spans.Count; i++)
        {
            var span = spans[i];
            var spanStart = span.Index;
            var spanEnd = span.EndIndex;
            if (spanStart >= lineFullEnd) break;
            var overlapStart = Math.Max(lineStartTextIndex, spanStart);
            var overlapEnd = Math.Min(lineFullEnd, spanEnd);
            if (overlapEnd > overlapStart)
            {
                var leftX = line.GetDistanceFromCharacterHit(new CharacterHit(overlapStart));
                var rightX = line.GetDistanceFromCharacterHit(new CharacterHit(overlapEnd));
                var width = Math.Max(rightX - leftX, 1);
                var isActive = i == FoundMatches.CurrentIndex;
                var brush = isActive ? _selectedMatchBrush : _selectionBrush;
                context.FillRectangle(brush, new Rect(leftX, currentY, width, line.Height));
            }
            if (spanEnd <= lineFullEnd && i == _nextMatchIndex) _nextMatchIndex++;
        }
    }

    private void OnFoundMatchesPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName != nameof(FindMatchState.CurrentIndex)) return;
        var span =  FoundMatches.Spans[FoundMatches.CurrentIndex];
        ChangeCaretIndex(Math.Clamp(span.EndIndex, 0, Document.Length));
        ClearSelection();
        InvalidateVisual();
        BringCaretIntoView();
    }

    private void OnFoundMatchesChanged(TextCanvas canvas, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is FindMatchState oldFoundMatches)
            oldFoundMatches.PropertyChanged -= OnFoundMatchesPropertyChanged;
        if (e.NewValue is FindMatchState newFoundMatches)
            newFoundMatches.PropertyChanged += OnFoundMatchesPropertyChanged;
        InvalidateVisual();
    }

    private static FindMatchState CoerceFoundMatches(AvaloniaObject @object, FindMatchState? foundMatches)
        => foundMatches ?? new FindMatchState();

    public FindMatchState FoundMatches
    {
        get => GetValue(FoundMatchesProperty);
        set => SetValue(FoundMatchesProperty, value);
    }

#endregion FIND_AND_REPLACE

    /// <summary>
    /// Draws the caret based on caretX, caretTop and caretBottom
    /// </summary>
    /// <param name="context">Drawing context to draw the caret on</param>
    /// <param name="caretX">X coordinate for the caret</param>
    /// <param name="caretTop">Top Y coordinate of the caret</param>
    /// <param name="caretBottom">Bottom Y coordinate of the caret</param>
    private void DrawCursor(DrawingContext context, double caretX,  double caretTop, double caretBottom)
    {
        if (!_isCursorVisible) return;

        var caretPen = new Pen(CaretBrush, 2.5);
        var top = new Point(caretX,  caretTop);
        var bottom = new Point(caretX, caretBottom);

        context.DrawLine(caretPen, top, bottom);
    }

    /// <summary>
    /// This is called as an essential part of the Rendering process.
    /// To keep things efficient, so we aren't formatting unchanged
    /// text every time we render the cursor, we use this method.
    /// When we just want to render the cursor, we call
    /// InvalidateVisual();
    /// But if we want to format and render changed text, we do:
    /// _lastFormatWidth = -1;
    /// InvalidateMeasure();
    /// InvalidateVisual();
    ///
    /// This method is called by InvalidateMeasure, and as we can see
    /// If our measure is negative, we get a new formatWidth, and use
    /// that value to format our lines again. This is the only pipeline
    /// where text is reformatted.
    /// </summary>
    /// <param name="availableSize"></param>
    /// <returns></returns>
    protected override Size MeasureOverride(Size availableSize)
    {
        var formatWidth = availableSize.Width;
        if (double.IsInfinity(formatWidth) || formatWidth <= 1)
        {
            formatWidth = Bounds.Width > 1 ? Bounds.Width : 720;
        }

        if (_formattedLines.Count == 0 || Math.Abs(_lastFormatWidth - formatWidth) > 0.1)
        {
            _lastFormatWidth = formatWidth;
            FormatLines(formatWidth);
            BringCaretIntoView();
        }

        double totalHeight = 0;
        foreach (var line in _formattedLines)
        {
            totalHeight += line.Height;
        }

        return new Size(availableSize.Width, totalHeight);
    }

    #endregion RENDER_PIPELINE

    #region POINTER_HANDLERS
    /// <summary>
    /// Receives a pointer press from off the canvas
    /// Specifically for our implementation, the page itself.
    /// That pointer press is passed into the internal method.
    /// </summary>
    /// <param name="e">The received pointer press.</param>
    public void ReceivePointer(PointerPressedEventArgs e)
    {
        OnPointerPressed(e);
    }

    /// <summary>
    /// Gets the hit index for a given pointer press
    /// </summary>
    /// <param name="mousePosition">The mouse position of a pointer press</param>
    /// <returns></returns>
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
                var newCaretIndex =
                    lineStartTextIndex + (hit.FirstCharacterIndex - lineStartTextIndex) + hit.TrailingLength;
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

    /// <summary>
    /// Receives and handles pointer press events
    /// Specifically, caret movement and selection dragging
    /// </summary>
    /// <param name="e">Pointer pressed event</param>
    protected override void OnPointerPressed(PointerPressedEventArgs e)
    {
        base.OnPointerPressed(e);
        Focus();

        if (_formattedLines.Count == 0 || Bounds.Width <= 0 || Bounds.Height <= 0) return;
        var rawPos = e.GetPosition(this);
        double clampedX;
        double clampedY;
        var formattedHeight = GetTotalFormattedHeight();
        var lookupPreferEndOfLine = _preferEndOfLine || rawPos.X > Bounds.Width;
        if (rawPos.Y < 0)
        {
            clampedX = 0.0;
            clampedY = 0.0;
        }else if (rawPos.Y > formattedHeight)
        {
            clampedX = Bounds.Width;
            clampedY = Math.Clamp(rawPos.Y, 0, formattedHeight);
        }
        else
        {
            clampedX = Math.Clamp(rawPos.X, 0.0, Bounds.Width);
            clampedY = Math.Clamp(rawPos.Y, 0.0, formattedHeight);
        }


        var mousePos = new  Point(clampedX, clampedY);

        var newCaretIndex = HitTestDocumentIndex(mousePos);
        if (HasSelection && e.GetCurrentPoint(this).Properties.IsRightButtonPressed)
        {
            var (selectionStart, selectionEnd) = SelectionRange;
            if (newCaretIndex >= selectionStart && newCaretIndex <= selectionEnd)
            {
                e.Handled = true;
                return;
            }
        }
        var hadSelection = HasSelection;
        TryGetLineForIndex(newCaretIndex, lookupPreferEndOfLine, out var newCaretSpan);
        var isLastLine = newCaretSpan.Index == _formattedLines.Count - 1;
        var isEmptyLine = IsBlankLine(newCaretSpan.Line);
        var preferEndOfLine = !isLastLine &&
                              !isEmptyLine &&
                              newCaretSpan.Line.NewLineLength == 0 &&
                              newCaretIndex == newCaretSpan.TextEnd;
        var caretChanged = _caretIndex != newCaretIndex || _preferEndOfLine != preferEndOfLine;
        _preferEndOfLine = preferEndOfLine;
        _selectionAnchor = newCaretIndex;
        ChangeCaretIndex(newCaretIndex);
        _cursorX = null;
        if (caretChanged || hadSelection) UpdateSelectedStyleFromSelection();
        e.Pointer.Capture(this);
        ResetCaretBlink();
        InvalidateVisual();
        e.Handled = true;
    }

    /// <summary>
    /// Gets the total height for all formatted lines
    /// </summary>
    /// <returns>Total height of all lines</returns>
    private double GetTotalFormattedHeight()
    {
        return _formattedLines.Sum(line => line.Height);
    }

    /// <summary>
    /// Tracks a pointer when dragged.
    /// </summary>
    /// <param name="e">Pointer event</param>
    protected override void OnPointerMoved(PointerEventArgs e)
    {
        base.OnPointerMoved(e);
        if (!ReferenceEquals(e.Pointer.Captured, this)) return;
        var point = e.GetCurrentPoint(this);
        if (!point.Properties.IsLeftButtonPressed) return;
        var hitIndex = HitTestDocumentIndex(point.Position);
        if (_caretIndex == hitIndex) return;
        ChangeCaretIndex(hitIndex);
        _cursorX = null;
        UpdateSelectedStyleFromSelection();
        ResetCaretBlink();
        InvalidateVisual();
    }

    /// <summary>
    /// Handles when a pointer drag is completed
    /// </summary>
    /// <param name="e">Pointer release event</param>
    protected override void OnPointerReleased(PointerReleasedEventArgs e)
    {
        base.OnPointerReleased(e);
        if(!ReferenceEquals(e.Pointer.Captured, this)) return;
        e.Pointer.Capture(null);
        e.Handled = true;
    }

    #endregion POINTER_HANDLERS

    #region TEXT_INPUT
    /// <summary>
    /// Handles text inserted via typing on the keyboard
    /// Acts as a fallthrough for OnKeyDown()
    /// </summary>
    /// <param name="e">Text Input event</param>
    protected override void OnTextInput(TextInputEventArgs e)
    {
        base.OnTextInput(e);
        if (string.IsNullOrEmpty(e.Text)) return;
        if (InsertText(e.Text))
            e.Handled = true;
    }

    /// <summary>
    /// The method actually responsible for inserting text
    /// Into the document
    /// </summary>
    /// <param name="text">Text to be inserted</param>
    /// <returns></returns>
    private bool InsertText(string text)
    {
        var style = SelectedStyle;
        if (style is null && HasSelection)
            style = Document.Slice(SelectionRange.start, 1)[0].Style;
        if (style is TextStyle or null)
        {
            if (HasSelection)
            {
                var (start, end) = SelectionRange;
                Document.Replace(start, end - start, new TextWord(text, (TextStyle?)style));
                ChangeCaretIndex(start);
            }
            else
            {
                Document.Insert(_caretIndex, new TextWord(text, (TextStyle?)style));
            }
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

        _dirtySpacing = true;
        ChangeCaretIndex(_caretIndex + text.Length);
        _preferEndOfLine = false;
        _cursorX = null;
        ClearSelection();
        _lastFormatWidth = -1;
        ResetCaretBlink();
        InvalidateMeasure();
        return true;
    }

    /// <summary>
    /// Inserts a list of words at the caret, with each word keeping its own
    /// style instead of taking <see cref="SelectedStyle"/>.
    /// </summary>
    private void InsertWords(IReadOnlyList<IWord> words)
    {
        if (HasSelection)
        {
            OnBackspace();
        }
        var length = 0;
        foreach (var word in words)
        {
            Document.Insert(_caretIndex + length, word);
            length += word.Length;
        }

        _dirtySpacing = true;
        ChangeCaretIndex(_caretIndex + length);
        _preferEndOfLine = false;
        _cursorX = null;
        ClearSelection();
        _lastFormatWidth = -1;
        ResetCaretBlink();
        InvalidateMeasure();
    }
    #endregion TEXT_INPUT

    #region USER_INPUT_HANDLERS

    /// <summary>
    /// Helper for OnKeyDown.
    /// Bundles common actions into one method
    /// </summary>
    /// <param name="e">Key down event</param>
    /// <param name="keepSelection">Whether to keep or remove selection</param>
    private void Handled(KeyEventArgs e, bool keepSelection = false)
    {
        e.Handled = true;
        if(!keepSelection) ClearSelection();
        UpdateSelectedStyleFromSelection();
        ResetCaretBlink();
        InvalidateVisual();
        BringCaretIntoView();
    }

    /// <summary>
    /// Handles Key inputs, like document navigation and commands
    /// </summary>
    /// <param name="e">Key down event</param>
    protected override void OnKeyDown(KeyEventArgs e)
    {
        var cmd = this.GetPlatformSettings()?.HotkeyConfiguration.CommandModifiers
                  ?? (OperatingSystem.IsMacOS() ? KeyModifiers.Meta : KeyModifiers.Control);
        var modifiers = e.KeyModifiers;
        if (cmd != KeyModifiers.Control)
        {
            var hasCmd = modifiers.HasFlag(cmd);
            modifiers &= ~cmd & KeyModifiers.Control;
            if(hasCmd) modifiers |= KeyModifiers.Control;
        }
        switch (e.Key, modifiers)
        {
            case (Key.Z, KeyModifiers.Control):
                Undo();
                Handled(e);
                break;
            case (Key.Z, KeyModifiers.Control | KeyModifiers.Shift):
            case (Key.Y, KeyModifiers.Control):
                Redo();
                Handled(e);
                break;
            case (Key.X, KeyModifiers.Control):
                Cut();
                Handled(e);
                break;
            case (Key.C, KeyModifiers.Control):
                Copy();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.V, KeyModifiers.Control):
                _ = Paste();
                Handled(e);
                break;
            case (Key.A, KeyModifiers.Control):
                SelectAll();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.Home, KeyModifiers.Shift):
                OnHome();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.End, KeyModifiers.Shift):
                OnEnd();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.PageUp, KeyModifiers.Shift):
                OnPageUp();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.PageDown, KeyModifiers.Shift):
                OnPageDown();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.Left, KeyModifiers.Shift):
                MoveLeft();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.Right, KeyModifiers.Shift):
                MoveRight();
                _cursorX = null;
                Handled(e, true);
                break;
            case (Key.Up, KeyModifiers.Shift):
                OnCursorMoveVertical(-1);
                Handled(e, true);
                break;
            case (Key.Down, KeyModifiers.Shift):
                OnCursorMoveVertical(1);
                Handled(e, true);
                break;
            case (Key.Left, _):
                MoveLeft();
                _cursorX = null;
                Handled(e); break;
            case (Key.Right, _):
                MoveRight();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.Up, _):
                OnCursorMoveVertical(-1);
                Handled(e);
                break;
            case (Key.Down, _):
                OnCursorMoveVertical(1);
                Handled(e);
                break;
            case (Key.Back, _):
                OnBackspace();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.Delete, _):
                OnDelete();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.Enter, _):
                InsertText("\n");
                Handled(e);
                break;
            case (Key.Tab, _):
                InsertText("    ");
                Handled(e);
                break;
            case (Key.Home, _):
                OnHome();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.End, _):
                OnEnd();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.PageUp, _):
                OnPageUp();
                _cursorX = null;
                Handled(e);
                break;
            case (Key.PageDown, _):
                OnPageDown();
                _cursorX = null;
                Handled(e);
                break;
        }
        base.OnKeyDown(e);
    }

    private void OnBackspace()
    {
        if (HasSelection)
        {
            var (start, end) = SelectionRange;
            Document.Remove(start, end - start);
            ChangeCaretIndex(start);
        }
        else if (_caretIndex > 0)
        {
            Document.Remove(_caretIndex - 1);
            ChangeCaretIndex(_caretIndex - 1);
        }
        _dirtySpacing = true;
        _preferEndOfLine = false;
    }

    private void OnDelete()
    {
        if (HasSelection)
        {
            var (start, end) = SelectionRange;
            Document.Remove(start, end - start);
            ChangeCaretIndex(start);
        }
        else if (_caretIndex < Document.Length)
        {
            Document.Remove(_caretIndex);
        }
        _dirtySpacing = true;
        _preferEndOfLine = false;
    }

    private void MoveRight()
    {
        if (_formattedLines.Count == 0)
            return;

        if (TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var span))
        {
            var isLastLine = span.Index == _formattedLines.Count - 1;
            if (!isLastLine &&
                !IsBlankLine(span.Line) &&
                span.Line.NewLineLength == 0 &&
                _preferEndOfLine &&
                _caretIndex == span.TextEnd)
            {
                _preferEndOfLine = false;
                return;
            }
        }

        if (_caretIndex < Document.Length)
        {
            ChangeCaretIndex(_caretIndex + 1);

            if (TryGetLineForIndex(_caretIndex - 1, false, out var prevSpan))
            {
                var isLastLine = prevSpan.Index == _formattedLines.Count - 1;
                _preferEndOfLine = !isLastLine &&
                                   !IsBlankLine(prevSpan.Line) &&
                                   prevSpan.Line.NewLineLength == 0 &&
                                   _caretIndex == prevSpan.TextEnd;
            }
            else
            {
                _preferEndOfLine = false;
            }
        }
    }

    private void MoveLeft()
    {
        if (_formattedLines.Count == 0)
            return;

        if (TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var span))
        {
            if (span.Index > 0 &&
                !IsBlankLine(span.Line) &&
                !_preferEndOfLine &&
                _caretIndex == span.Start)
            {
                var prevSpan = GetLineSpan(span.Index - 1);
                if (!IsBlankLine(prevSpan.Line) && prevSpan.Line.NewLineLength == 0)
                {
                    _preferEndOfLine = true;
                    return;
                }
            }
        }

        if (_caretIndex > 0)
        {
            ChangeCaretIndex(_caretIndex - 1);
            _preferEndOfLine = false;
        }
    }

    private void OnCursorMoveVertical(int direction) // 1 for down, -1 for up
    {
        if (_formattedLines.Count == 0) return;
        if (!TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var currentSpan)) return;
        var targetLineIndex = currentSpan.Index + direction;
        if (targetLineIndex < 0 || targetLineIndex >= _formattedLines.Count) return;
        var currentLine = currentSpan.Line;
        var targetSpan = GetLineSpan(targetLineIndex);
        var targetLine = targetSpan.Line;
        if (_cursorX is null)
        {
            var currentHit = new CharacterHit(_caretIndex);
            _cursorX = currentLine.GetDistanceFromCharacterHit(currentHit);
        }
        var targetHit = targetLine.GetCharacterHitFromDistance(_cursorX.Value);
        var newCaretIndex = targetHit.FirstCharacterIndex + targetHit.TrailingLength;
        var maxLineIndex = targetLine.FirstTextSourceIndex + targetLine.Length;
        ChangeCaretIndex(Math.Clamp(newCaretIndex, targetSpan.Start, maxLineIndex));
        var isLastTargetLine = targetLineIndex == _formattedLines.Count - 1;
        var isEmptyTargetLine = targetLine.Length == 0 || targetSpan.Start == maxLineIndex;
        _preferEndOfLine = !isLastTargetLine &&
                           !isEmptyTargetLine &&
                           targetLine.NewLineLength == 0 &&
                           _caretIndex == maxLineIndex;
    }

    private void OnHome()
    {
        if (_formattedLines.Count == 0)
            return;

        if (!TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var span))
            return;

        ChangeCaretIndex(span.Start);
        _preferEndOfLine = false;
    }

    private void OnEnd()
    {
        if (_formattedLines.Count == 0)
            return;

        if (!TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var span))
            return;

        var isLastLine = span.Index == _formattedLines.Count - 1;

        ChangeCaretIndex(span.TextEnd);
        _preferEndOfLine = !isLastLine && !IsBlankLine(span.Line) && span.Line.NewLineLength == 0;
    }

    private void OnPageDown()
    {
        if (_formattedLines.Count == 0) return;

        var currentLineIndex = GetCurrentLineIndex();
        if (currentLineIndex == _formattedLines.Count - 1)
        {
            ChangeCaretIndex(Document.Length);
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
        ChangeCaretIndex(GetIndexInLine(targetLineIndex, 0));
    }

    private void OnPageUp()
    {
        if (_formattedLines.Count == 0) return;

        var currentLineIndex = GetCurrentLineIndex();
        if (currentLineIndex == 0)
        {
            ChangeCaretIndex(0);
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
        ChangeCaretIndex(GetIndexInLine(targetLineIndex, _formattedLines[targetLineIndex].Length - 1));
    }

    public void Cut()
    {
        if (!HasSelection) return;
        Copy();
        OnBackspace();
        _cursorX = null;
    }

    public void Copy()
    {
        if (!HasSelection) return;
        var (start, end) = SelectionRange;
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        var words = Document.Slice(start, end - start);
        var text = string.Empty;
        foreach (var word in words)
        {
            if (word is TextWord textWord)
                text += textWord.Text;
            else
                text += ' ';
        }
        _copiedWords = new CopiedWords(text, words);
        clipboard.SetTextAsync(text);
    }

    public async Task Paste()
    {
        var clipboard = TopLevel.GetTopLevel(this)?.Clipboard;
        if (clipboard is null) return;
        var text = await clipboard.TryGetTextAsync();
        if (text is not null)
        {
            if (GetCopiedWords(text) is { } words)
            {
                InsertWords(words);
            }
            else
                InsertText(text);
            return;
        }
        IStorageItem? file = await clipboard.TryGetFileAsync();
        if (file is not null)
        {
            Bitmap image = new(file.Path.LocalPath);
            PasteBitmap(image);
            return;
        }
        var bitmap = await clipboard.TryGetBitmapAsync();
        if (bitmap is not null)
        {
            PasteBitmap(bitmap);
        }
    }

    private void PasteBitmap(Bitmap bitmap)
    {
        var style = SelectedStyle;
        if (style is ImageStyle imageStyle)
        {
            using MemoryStream stream = new();
            bitmap.Save(stream, new PngBitmapEncoderOptions()
            {
                CompressionLevel = CompressionLevel.Optimal
            });
            TemporaryImageWord image = new(stream.ToArray(), "image/png", imageStyle);
            Document.Insert(_caretIndex, image);
        }
        else
        {
            var dialog = MessageDialog.Warning("Attempting to put non-image style onto image.");
            if (Application.Current?.ApplicationLifetime is IClassicDesktopStyleApplicationLifetime { MainWindow: not null } desktop)
            {
                _ = dialog.ShowDialog(desktop.MainWindow);
            }
        }
    }

    /// <summary>
    /// Undoes a previous action on the document
    /// </summary>
    public void Undo()
    {
        var lastEvent = Document.Undo();
        if(lastEvent is null) return;
        UndoRedoCursorReset(lastEvent, EditAction.Undo);
    }

    /// <summary>
    /// Redoes a previously undone action on the document
    /// </summary>
    public void Redo()
    {
        var lastEvent = Document.Redo();
        if(lastEvent is null) return;
        UndoRedoCursorReset(lastEvent, EditAction.Redo);
    }

    /// <summary>
    /// Handles setting the cursor for undo/redo events
    /// </summary>
    /// <param name="lastEvent">The event that was just undone/redone</param>
    /// <param name="action">Enum of Undo or Redo</param>
    private void UndoRedoCursorReset(IWordListEvent lastEvent, EditAction action)
    {
        var targetIndex = lastEvent.Index + lastEvent.GetCaretOffset(action);
        ChangeCaretIndex(Math.Clamp(targetIndex, 0, Document.Length));
        ClearSelection();
        UpdateSelectedStyleFromSelection();
    }

    /// <summary>
    /// Returns fresh copies of the words from the last <see cref="Copy"/>, or
    /// null if the clipboard no longer holds that copy's text or any of its
    /// styles don't belong to this document (paste as plain text instead).
    /// </summary>
    private List<IWord>? GetCopiedWords(string clipboardText)
    {
        if (_copiedWords is not { } copied || copied.Text != clipboardText)
            return null;
        if (!copied.Words.All(word => word.Style is null || Document.Styles.Contains(word.Style)))
            return null;
        return copied.Words.Select(word => word.Copy()).ToList();
    }

    private record CopiedWords(string Text, List<IWord> Words);

    public void SelectAll()
    {
        _selectionAnchor = 0;
        ChangeCaretIndex(Document.Length);
        _preferEndOfLine = false;
    }
    #endregion USER_INPUT_HANDLERS

    #region HELPERS
    private static bool IsBlankLine(TextLine line)
    {
        return line.Length <= 1;
    }

    private int GetCurrentLineIndex()
    {
        return TryGetLineForIndex(_caretIndex, _preferEndOfLine, out var span)
            ? span.Index
            : 0;
    }

    private readonly record struct LineSpan(
        int Index,
        TextLine Line,
        int Start,
        int TextEnd,
        int FullEnd);

    /// <summary>
    /// Attempts to find what line a given index is on
    /// </summary>
    /// <param name="characterIndex">A given character index</param>
    /// <param name="preferEndOfLine">Whether the caret wants to be on the end of a line or beginning of the next</param>
    /// <param name="span">A LineSpan for the line the character index is on</param>
    /// <returns></returns>
    private bool TryGetLineForIndex(int characterIndex, bool preferEndOfLine, out LineSpan span)
    {
        var lineStart = 0;
        for (var i = 0; i < _formattedLines.Count; i++)
        {
            var line = _formattedLines[i];
            var lineTextEnd = lineStart + line.Length;
            var lineFullEnd = lineTextEnd + line.NewLineLength;
            var isLastLine = i == _formattedLines.Count - 1;

            var isSoftWrappedEnd = !isLastLine && line.NewLineLength == 0 && characterIndex == lineTextEnd;
            var matches = isLastLine
                ? (characterIndex >= lineStart && characterIndex <= lineFullEnd)
                : (preferEndOfLine && isSoftWrappedEnd) ||
                  (characterIndex >= lineStart && characterIndex < lineFullEnd);

            if (matches)
            {
                span = new LineSpan(i, line, lineStart, lineTextEnd, lineFullEnd);
                return true;
            }

            lineStart = lineFullEnd;
        }

        span = default;
        return false;
    }

    /// <summary>
    /// Converts a line in _formattedLines into a LineSpan struct
    /// </summary>
    /// <param name="lineIndex">The index of a line we want to convert</param>
    /// <returns>A LineSpan version of the line at _formattedLines(lineIndex)</returns>
    private LineSpan GetLineSpan(int lineIndex)
    {
        var lineStart = 0;
        for (var i = 0; i < lineIndex; i++)
        {
            var prior = _formattedLines[i];
            lineStart += prior.Length + prior.NewLineLength;
        }

        var line = _formattedLines[lineIndex];
        var textEnd = lineStart + line.Length;
        var fullEnd = textEnd + line.NewLineLength;

        return new LineSpan(lineIndex, line, lineStart, textEnd, fullEnd);
    }

    public static readonly StyledProperty<TextSelectionState> SelectionStateProperty
        = AvaloniaProperty.Register<TextCanvas, TextSelectionState>(nameof(SelectionState));

    public TextSelectionState SelectionState
    {
        get => GetValue(SelectionStateProperty);
        set => SetValue(SelectionStateProperty, value);
    }

    private void SetSelectionState()
    {
        SelectionState = new(_caretIndex, SelectionRange.start, SelectionRange.end);
    }

    private void ChangeCaretIndex(int newCaretIndex)
    {
        _caretIndex = newCaretIndex;
        SetSelectionState();
    }

    /// <summary>
    /// Gets the overall index of a given character position in a line
    /// </summary>
    /// <param name="targetLineIndex">Index of the line we want an index within</param>
    /// <param name="position">Position of the character in the line</param>
    /// <returns>Overall document index of position</returns>
    private int GetIndexInLine(int targetLineIndex, int position)
    {
        var currentIndex = 0;
        for (var i = 0; i < targetLineIndex; i++)
        {
            currentIndex += _formattedLines[i].Length + _formattedLines[i].NewLineLength;
        }

        return currentIndex + position;
    }

    /// <summary>
    /// Resets the blink timer for the caret
    /// </summary>
    private void ResetCaretBlink()
    {
        _isCursorVisible = true;
        _cursorBlinkTimer.Stop();
        _cursorBlinkTimer.Start();
    }

    /// <summary>
    /// Clears selection by setting the selection anchor
    /// To the caret index, which makes our selection range 0
    /// </summary>
    private void ClearSelection()
    {
        if (_caretIndex == _selectionAnchor) return;
        _selectionAnchor = _caretIndex;
        SetSelectionState();
    }

    /// <summary>
    /// Changes the SelectedStyle property to the style
    /// at the carets current position
    /// </summary>
    private void UpdateSelectedStyleFromSelection()
    {
        IStyle? style;
        if (HasSelection)
        {
            style = GetSelectionStyle();
        }
        else
        {
            if (Document.IsEmpty) return;
            var probe = Math.Min(_caretIndex, Document.Length);
            if (probe == Document.Length || (probe > 0 && (_preferEndOfLine || !IsLineBreakAt(probe - 1))))
                probe = Math.Max(0, probe - 1);
            var slice = Document.Slice(probe, 1);
            if (slice.Count == 0) return;
            style = slice[0].Style;
        }

        _isUpdatingSelectedStyle = true;
        try
        {
            SelectedStyle = style;
        }
        finally
        {
            _isUpdatingSelectedStyle = false;
        }
    }

    /// <summary>
    /// Determines if a given index is a line break
    /// </summary>
    /// <param name="index">Index to be checked</param>
    /// <returns></returns>
    private bool IsLineBreakAt(int index)
        => Document.Slice(index, 1) is [TextWord { Text: "\n" }];

    private IStyle? GetSelectionStyle()
    {
        var (start, end) = SelectionRange;
        var styles = Document.Slice(start, end - start)
            .Select(word => word.Style)
            .Distinct()
            .Take(2)
            .ToList();
        return styles.Count == 1 ? styles[0] : null;
    }

    private Rect GetCaretBounds()
    {
        var caretSize = SelectedStyle is TextStyle selectedStyle ? selectedStyle.FontSize : 16;

        if (_formattedLines.Count == 0)
        {
            return new Rect(0, caretSize * 0.2, 2, caretSize + (caretSize * 0.1));
        }

        double currentY = 0;
        var lineStartTextIndex = 0;

        for (var lineIndex = 0; lineIndex < _formattedLines.Count; lineIndex++)
        {
            var line = _formattedLines[lineIndex];
            var isLastLine = lineIndex == _formattedLines.Count - 1;
            var lineTextEnd = lineStartTextIndex + line.Length;
            var lineFullEnd = lineTextEnd + line.NewLineLength;

            var isEmpty = IsBlankLine(line);
            var isSoftWrappedEnd = !isLastLine && !isEmpty && line.NewLineLength == 0 && _caretIndex == lineTextEnd;
            var isAtLineStart = _caretIndex == lineStartTextIndex;
            var claimsStart = isAtLineStart && (lineStartTextIndex == 0 || !_preferEndOfLine);

            var isCaretInLine = isLastLine
                ? (claimsStart || (_caretIndex > lineStartTextIndex && _caretIndex <= lineFullEnd))
                : (isSoftWrappedEnd && _preferEndOfLine) ||
                  claimsStart ||
                  (_caretIndex > lineStartTextIndex && _caretIndex < lineFullEnd);

            if (isCaretInLine)
            {
                var caretX = line.GetDistanceFromCharacterHit(new CharacterHit(_caretIndex));
                var caretTop = currentY + (line.Baseline - caretSize) + (caretSize * 0.2);
                var caretBottom = currentY + line.Baseline + (caretSize * 0.1);
                var height = Math.Max(caretBottom - caretTop, 4);

                return new Rect(Math.Max(0, caretX - 2), caretTop, 6, height);
            }

            currentY += line.Height;
            lineStartTextIndex = lineFullEnd;
        }

        return new Rect(0, Math.Max(0, currentY - caretSize), 6, caretSize);
    }

    private void BringCaretIntoView()
    {
        var caretRect = GetCaretBounds().Inflate(new Thickness(8, 12));
        this.BringIntoView(caretRect);
    }
    #endregion HELPERS

    #region SUBSCRIPTION_HANDLERS
    private static LevisDocument CoerceDocument(AvaloniaObject sender, LevisDocument? document)
        => document ?? new LevisDocument();

    private void OnDocumentContentChanged(object? sender, EventArgs eventArgs)
    {
        _dirtySpacing = true;
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }

    private void OnDocumentStyleModified(object? sender, IStyle style)
    {
        _dirtySpacing = true;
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
            oldDocument.StyleAdded -= OnDocumentStyleModified;
            oldDocument.StyleRemoved -= OnDocumentStyleModified;
        }
        if (eventArgs.NewValue is LevisDocument newDocument)
        {
            newDocument.ContentChanged += OnDocumentContentChanged;
            newDocument.StyleModified += OnDocumentStyleModified;
            newDocument.StyleAdded += OnDocumentStyleAdded;
            newDocument.StyleRemoved += OnDocumentStyleRemoved;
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

    protected override void OnPropertyChanged(AvaloniaPropertyChangedEventArgs change)
    {
        base.OnPropertyChanged(change);
        if (change.Property == SelectedStyleProperty)
            OnSelectedStyleChanged();
    }

    private void OnSelectedStyleChanged()
    {
        if (!_isUpdatingSelectedStyle && SelectedStyle is not null)
            ApplyStyleToSelection(SelectedStyle);
        Focus();
        InvalidateMeasure();
    }

    public void ApplyStyleToSelection(IStyle? style)
    {
        if (!HasSelection) return;
        var (start, end) = SelectionRange;
        Document.ApplyStyle(start, end - start, style);
        UpdateSelectedStyleFromSelection();
    }

    private void OnDocumentStyleAdded(object? sender, IStyle style)
    {
        //I actually don't even know what this should theoretically do
    }

    private void OnDocumentStyleRemoved(object? sender, IStyle style)
    {
        _dirtySpacing = true;
        _lastFormatWidth = -1;
        InvalidateMeasure();
        InvalidateVisual();
    }
    #endregion SUBSCRIPTION_HANDLERS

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

    /// <summary>
    /// Currently not used.
    /// This method will get the scroll offset if necessary
    /// </summary>
    private double VerticalScrollOffset
    {
        get
        {
            var scrollViewer = this.FindAncestorOfType<ScrollViewer>();
            return scrollViewer?.Offset.Y ?? 0;
        }
    }
}
