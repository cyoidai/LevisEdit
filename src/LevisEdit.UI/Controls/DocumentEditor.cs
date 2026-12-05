using System;
using System.Collections.Generic;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Media;
using LevisEdit.Document;

namespace LevisEdit.UI.Controls;

public partial class DocumentEditor : UserControl
{
    public const double DEFAULT_ZOOM = 1.0;

    public DocumentEditor()
    {
        InitializeComponent();
        SetCurrentValue(DocumentProperty, new LevisDocument());
        DocumentProperty.Changed.AddClassHandler<DocumentEditor>(OnDocumentChanged);
        SetPageBackgroundColor();
        ActualThemeVariantChanged += OnActualThemeVariantChanged;
        m_pageBorder.PointerPressed += PageBorder_OnPointerPressed;
        m_findPopup.GetObservable(FindPopup.FindTextProperty).Subscribe(Find);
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

    public void Undo() => m_textCanvas.Undo();
    public void Redo() => m_textCanvas.Redo();

    public void Cut() => m_textCanvas.Cut();
    public void Copy() => m_textCanvas.Copy();
    public void Paste() => _ = m_textCanvas.Paste();
    public void SelectAll() => m_textCanvas.SelectAll();

    public void ZoomIn() => Zoom += 0.25;
    public void ZoomOut() => Zoom -= 0.25;
    public void ZoomReset() => Zoom = DEFAULT_ZOOM;

    public void OpenFindPopup()
    {
        m_findPopup.IsOpen = true;
        m_findPopup.FocusFindTextBox();
    }

    public void OpenReplacePopup()
    {
        OpenFindPopup();
    }

    private void Find(string query)
    {
        List<TextSpan> instances = Document.Search(query);
        FindMatchState foundMatches = new FindMatchState(instances, 1);
        m_textCanvas.FoundMatches = foundMatches;
    }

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
        if (e.KeyModifiers == KeyModifiers.Control)
        {
            switch (e.Key)
            {
            case Key.Z:
                Undo();
                goto handled;
            case Key.Y:
                Redo();
                goto handled;
            case Key.F:
                OpenFindPopup();
                goto handled;
            case Key.H:
                OpenReplacePopup();
                goto handled;
            case Key.OemPlus:
                ZoomIn();
                goto handled;
            case Key.OemMinus:
                ZoomOut();
                goto handled;
            }
        }
        if ((e.KeyModifiers & (KeyModifiers.Control | KeyModifiers.Shift)) != 0)
        {
            switch (e.Key)
            {
            case Key.Z:
                Redo();
                goto handled;
            }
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
        SetPageBackgroundColor();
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
}

public readonly record struct FindMatchState(IReadOnlyList<TextSpan> Spans, int ActiveIndex)
{
    public static readonly FindMatchState Empty = new(Array.Empty<TextSpan>(), -1);
}