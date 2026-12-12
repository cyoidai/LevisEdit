using System.ComponentModel;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Media;
using LevisEdit.Document;
using LevisEdit.UI.Base;
using LevisEdit.UI.Mvvm;

namespace LevisEdit.UI.Controls;

public partial class DocumentEditor : UserControl
{
    public const double DEFAULT_ZOOM = 1.0;

    public DocumentEditor()
    {
        InitializeComponent();
        InitializeFindAndReplace();
        SetCurrentValue(DocumentProperty, new LevisDocument());
        DocumentProperty.Changed.AddClassHandler<DocumentEditor>(OnDocumentChanged);
        SetPageBackgroundColor();
        ActualThemeVariantChanged += OnActualThemeVariantChanged;
        m_pageBorder.PointerPressed += PageBorder_OnPointerPressed;
        SetCurrentValue(FoundMatchesProperty, new FindMatchState());
        FindTextProperty.Changed.AddClassHandler<DocumentEditor>(OnFindTextChanged);
        MatchCaseProperty.Changed.AddClassHandler<DocumentEditor>(OnMatchCaseChanged);
    }

    public static readonly StyledProperty<LevisDocument> DocumentProperty
        = AvaloniaProperty.Register<DocumentEditor, LevisDocument>(
            nameof(Document), coerce: CoerceDocument);
    public static readonly StyledProperty<IStyle?> SelectedStyleProperty
        = AvaloniaProperty.Register<DocumentEditor, IStyle?>(nameof(SelectedStyle));
    public static readonly StyledProperty<double> ZoomProperty
        = AvaloniaProperty.Register<DocumentEditor, double>(
            nameof(Zoom), DEFAULT_ZOOM, coerce: CoerceZoom);
    public static readonly StyledProperty<bool> IsToolbarVisibleProperty
        = AvaloniaProperty.Register<DocumentEditor, bool>(nameof(IsToolbarVisible), true);
    public static readonly StyledProperty<IBrush> PageBackgroundColorProperty
        = AvaloniaProperty.Register<DocumentEditor, IBrush>(nameof(PageBackgroundColor));
    public static readonly StyledProperty<TextSelectionState> TextSelectionStateProperty
        = AvaloniaProperty.Register<DocumentEditor, TextSelectionState>(nameof(TextSelectionState));

    public void Undo() => m_textCanvas.Undo();
    public void Redo() => m_textCanvas.Redo();

    public void Cut() => m_textCanvas.Cut();
    public void Copy() => m_textCanvas.Copy();
    public void Paste() => _ = m_textCanvas.Paste();
    public void SelectAll() => m_textCanvas.SelectAll();

    public void ZoomIn() => Zoom += 0.25;
    public void ZoomOut() => Zoom -= 0.25;
    public void ZoomReset() => Zoom = DEFAULT_ZOOM;

#region FIND_AND_REPLACE

    public static readonly StyledProperty<string> FindTextProperty
        = AvaloniaProperty.Register<DocumentEditor, string>(nameof(FindText), string.Empty);
    public static readonly StyledProperty<string> ReplaceTextProperty
        = AvaloniaProperty.Register<DocumentEditor, string>(nameof(ReplaceText), string.Empty);
    public static readonly StyledProperty<bool> MatchCaseProperty
        = AvaloniaProperty.Register<DocumentEditor, bool>(nameof(MatchCase), false);
    public static readonly StyledProperty<FindMatchState> FoundMatchesProperty
        = AvaloniaProperty.Register<DocumentEditor, FindMatchState>(
            nameof(FoundMatches), coerce: CoerceFoundMatches);

    private void InitializeFindAndReplace()
    {
        m_findPopup.Replace += OnPopupReplace;
    }

    public void OpenFindPopup()
    {
        m_findPopup.IsOpen = true;
        m_findPopup.FocusFindTextBox();
    }

    public void OpenReplacePopup()
    {
        m_findPopup.IsReplaceOpen = true;
        m_findPopup.IsOpen = true;
        m_findPopup.FocusReplaceTextBox();
    }

    private void OnPopupReplace(object? sender, ReplaceEventArgs e)
    {
        if (string.IsNullOrEmpty(FindText) || FoundMatches.IsEmpty) return;
        switch (e.Kind)
        {
            case ReplaceKind.Single:
                Replace(e.ReplaceText);
                break;
            case ReplaceKind.All:
                ReplaceAll(e.ReplaceText);
                break;
        }
    }

    private void Find()
    {
        List<TextSpan> instances = Document.Search(FindText, MatchCase);
        FoundMatches = new FindMatchState(instances);
    }

    private void Replace(string replaceText)
    {
        var span = FoundMatches.Spans[FoundMatches.CurrentIndex];
        var style = Document.Slice(span.Index, 1)[0].Style;
        if(style is not TextStyle textStyle) throw new InvalidOperationException();
        Document.Replace(span.Index, span.Offset, new TextWord(replaceText, textStyle));
    }

    private void ReplaceAll(string replaceText)
    {
        var spans = new List<TextSpan>(FoundMatches.Spans);
        spans.Reverse();
        foreach (var span in spans)
        {
            var style = Document.Slice(span.Index, 1)[0].Style;
            if(style is not TextStyle textStyle) throw new InvalidOperationException();
            Document.Replace(span.Index, span.Offset, new TextWord(replaceText, textStyle));
        }
        Document.ReplaceAll(spans.Count);
    }

    private void OnFindTextChanged(DocumentEditor editor, AvaloniaPropertyChangedEventArgs args) => Find();
    private void OnMatchCaseChanged(DocumentEditor editor, AvaloniaPropertyChangedEventArgs args) => Find();

    private static FindMatchState CoerceFoundMatches(AvaloniaObject @object, FindMatchState foundMatches)
        => foundMatches ?? new FindMatchState();

    public string FindText
    {
        get => GetValue(FindTextProperty);
        set => SetValue(FindTextProperty, value);
    }

    public string ReplaceText
    {
        get => GetValue(ReplaceTextProperty);
        set => SetValue(ReplaceTextProperty, value);
    }

    public bool MatchCase
    {
        get => GetValue(MatchCaseProperty);
        set => SetValue(MatchCaseProperty, value);
    }

    public FindMatchState FoundMatches
    {
        get => GetValue(FoundMatchesProperty);
        set => SetValue(FoundMatchesProperty, value);
    }

#endregion FIND_AND_REPLACE

    private void OnActualThemeVariantChanged(object? sender, EventArgs e) => SetPageBackgroundColor();
    private void SetPageBackgroundColor()
    {
        if (!Document.PageStyle.Color.IsEmpty)
            PageBackgroundColor = new SolidColorBrush(Utils.ToAvaloniaColor(Document.PageStyle.Color, ActualThemeVariant));
        else
            PageBackgroundColor = ActualThemeVariant == Avalonia.Styling.ThemeVariant.Light
                ? Brushes.White
                : new SolidColorBrush(Color.Parse("#212121"));
    }

    private void LayoutTransform_OnPointerWheelChanged(object? sender, PointerWheelEventArgs e)
    {
        if ((e.KeyModifiers & KeyModifiers.Control) != 0)
        {
            e.Delta.Deconstruct(out double x, out double y);
            if (y > 0) ZoomIn();
            if (y < 0) ZoomOut();
            e.Handled = true;
        }
        else
            base.OnPointerWheelChanged(e);
    }

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key, e.KeyModifiers)
        {
        case (Key.Z, KeyModifiers.Control):
            Undo();
            goto handled;
        case (Key.Z, KeyModifiers.Control | KeyModifiers.Shift):
            Redo();
            goto handled;
        case (Key.Y, KeyModifiers.Control):
            Redo();
            goto handled;
        case (Key.F, KeyModifiers.Control):
            OpenFindPopup();
            goto handled;
        case (Key.H, KeyModifiers.Control):
            OpenReplacePopup();
            goto handled;
        case (Key.OemPlus, KeyModifiers.Control):
            ZoomIn();
            goto handled;
        case (Key.OemMinus, KeyModifiers.Control):
            ZoomOut();
            goto handled;
        }
        base.OnKeyDown(e);
        return;
    handled:
        e.Handled = true;
    }

    private void PageBorder_OnPointerPressed(object? sender, PointerPressedEventArgs e)
    {
        m_textCanvas.ReceivePointer(e);
    }

    public static readonly IValueConverter PageMarginConverter
        = new FuncValueConverter<Margin, Thickness>(m
            => new Thickness(m.Left, m.Top, m.Right, m.Bottom));

    private void OnDocumentChanged(DocumentEditor control, AvaloniaPropertyChangedEventArgs e)
    {
        if (e.OldValue is LevisDocument oldDocument)
        {
            oldDocument.ContentChanged -= OnDocumentContentChanged;
            oldDocument.PageStyle.PropertyChanged -= OnDocumentPageStylePropertyChanged;
        }
        if (e.NewValue is LevisDocument newDocument)
        {
            newDocument.ContentChanged += OnDocumentContentChanged;
            newDocument.PageStyle.PropertyChanged += OnDocumentPageStylePropertyChanged;
        }
        SetPageBackgroundColor();
    }

    private void OnDocumentPageStylePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(PageStyle.Color))
            SetPageBackgroundColor();
    }

    private void OnDocumentContentChanged(object? sender, EventArgs e)
    {
        Find();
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

    private static double CoerceZoom(AvaloniaObject control, double zoom)
        => Math.Clamp(zoom, 0.10, 5.00);

    private static LevisDocument CoerceDocument(AvaloniaObject control, LevisDocument? document)
        => document ?? new LevisDocument();

    public double Zoom
    {
        get => GetValue(ZoomProperty);
        set => SetValue(ZoomProperty, value);
    }

    public bool IsToolbarVisible
    {
        get => GetValue(IsToolbarVisibleProperty);
        set => SetValue(IsToolbarVisibleProperty, value);
    }

    public void ToggleToolbar() => IsToolbarVisible = !IsToolbarVisible;

    public IBrush PageBackgroundColor
    {
        get => GetValue(PageBackgroundColorProperty);
        private set => SetValue(PageBackgroundColorProperty, value);
    }

    public TextSelectionState TextSelectionState
    {
        get => GetValue(TextSelectionStateProperty);
        set => SetValue(TextSelectionStateProperty, value);
    }
}
