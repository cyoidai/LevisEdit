using System.Collections.ObjectModel;
using System.Diagnostics;
using System.Globalization;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Data.Converters;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Media;
using LevisEdit.UI.Base;

namespace LevisEdit.UI.Controls.Dialogs;

public partial class FontPicker : DialogBase
{
    public FontPicker()
        : this([])
    {}
    public FontPicker(IEnumerable<string> selectedFonts)
    {
        InitializeComponent();
        SetCurrentValue(SelectedFontsProperty, new ObservableCollection<string>(selectedFonts));
        SetCurrentValue(QueryResultsProperty, new ObservableCollection<string>());
        QueryFonts();
        m_filter.TextChanged += Filter_TextChanged;
    }

    public static readonly StyledProperty<ObservableCollection<string>> SelectedFontsProperty
        = AvaloniaProperty.Register<FontPicker, ObservableCollection<string>>(nameof(SelectedFonts));
    public static readonly StyledProperty<ObservableCollection<string>> QueryResultsProperty
        = AvaloniaProperty.Register<FontPicker, ObservableCollection<string>>(nameof(QueryResults));

    private void Filter_TextChanged(object? sender, TextChangedEventArgs e)
    {
        QueryFonts();
    }

    private void QueryFonts()
    {
        QueryResults.Clear();
        string? query = m_filter.Text;
        if (string.IsNullOrWhiteSpace(query))
        {
            foreach (FontFamily font in FontManager.Current.SystemFonts)
                if (!string.IsNullOrWhiteSpace(font.Name))
                    QueryResults.Add(font.Name);
        }
        else
        {
            foreach (FontFamily font in FontManager.Current.SystemFonts)
                if (!string.IsNullOrWhiteSpace(font.Name))
                    if (font.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
                        QueryResults.Add(font.Name);
        }
    }

    private void SelectFont(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is string fontName)
            if (!SelectedFonts.Contains(fontName))
                SelectedFonts.Add(fontName);
        e.Handled = true;
    }

    private void SelectFontManually(object? sender, RoutedEventArgs e)
    {
        string? font = m_filter.Text;
        if (!string.IsNullOrWhiteSpace(font))
            SelectedFonts.Add(font);
        e.Handled = true;
    }

    private void DeselectFont(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is string fontName)
            SelectedFonts.Remove(fontName);
        e.Handled = true;
    }

    private void MoveFontUp(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is string fontName)
        {
            int i = SelectedFonts.IndexOf(fontName);
            if (i >= 0)
                SelectedFonts.Move(i, Math.Clamp(i - 1, 0, SelectedFonts.Count - 1));
        }
        e.Handled = true;
    }

    private void MoveFontDown(object? sender, RoutedEventArgs e)
    {
        if (sender is Button button && button.DataContext is string fontName)
        {
            int i = SelectedFonts.IndexOf(fontName);
            if (i >= 0)
                SelectedFonts.Move(i, Math.Clamp(i + 1, 0, SelectedFonts.Count - 1));
        }
        e.Handled = true;
    }

    private void Ok(object? sender, RoutedEventArgs e) => Close(true);
    private void Cancel(object? sender, RoutedEventArgs e) => Close(false);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
        {
            Close(false);
            goto handled;
        }
        base.OnKeyDown(e);
        return;
    handled:
        e.Handled = true;
    }

    public ObservableCollection<string> SelectedFonts
        => GetValue(SelectedFontsProperty);

    public ObservableCollection<string> QueryResults
        => GetValue(QueryResultsProperty);
}
