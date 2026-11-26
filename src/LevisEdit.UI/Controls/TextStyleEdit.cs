using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;
using LevisEdit.Document;
using LevisEdit.UI.Controls.Dialogs;

namespace LevisEdit.UI.Controls;

public partial class TextStyleEdit : UserControl
{
    public TextStyleEdit()
    {
        InitializeComponent();
        TextStyleProperty.Changed.AddClassHandler<TextStyleEdit>(OnTextStyleChanged);
        m_alignLeft.Click += OnAlignLeftClick;
        m_alignCenter.Click += OnAlignCenterClick;
        m_alignRight.Click += OnAlignRightClick;
        m_alignJustify.Click += OnAlignJustifyClick;
        m_textColor.ColorPicked += OnTextColorPicked;
        m_textColorInvert.Click += OnTextColorInvertClick;
        m_highlightColor.ColorPicked += OnHighlightColorPicked;
        m_highlightColorInvert.Click += OnHighlightColorInvertClick;
    }

    public static readonly StyledProperty<TextStyle> TextStyleProperty
        = AvaloniaProperty.Register<TextStyleEdit, TextStyle>(
            nameof(TextStyle), coerce: CoerceTextStyle);

    private void OpenFontPicker(object? sender, RoutedEventArgs e)
    {
        _ = OpenFontPicker();
    }

    private async Task OpenFontPicker()
    {
        string[] selectedFonts = TextStyle.FontFamily.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        FontPicker dialog = new(selectedFonts);
        Window? window = TopLevel.GetTopLevel(this) as Window;
        if (window is not null)
        {
            bool success = await dialog.ShowDialog<bool>(window);
            if (success)
            {
                if (dialog.SelectedFonts.Count == 0)
                    TextStyle.FontFamily = "sans-serif";
                else
                    TextStyle.FontFamily = string.Join(", ", dialog.SelectedFonts);
            }
        }
    }

    private void OnTextStyleChanged(TextStyleEdit control, AvaloniaPropertyChangedEventArgs eventArgs)
    {
        if (eventArgs.NewValue is TextStyle textStyle)
        {
            m_alignLeft.IsChecked = textStyle.TextAlignment == TextAlignment.Left;
            m_alignCenter.IsChecked = textStyle.TextAlignment == TextAlignment.Center;
            m_alignRight.IsChecked = textStyle.TextAlignment == TextAlignment.Right;
            m_alignJustify.IsChecked = textStyle.TextAlignment == TextAlignment.Justify;
        }
    }

    private void OnAlignLeftClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_alignLeft.IsChecked ?? false)
        {
            TextStyle.TextAlignment = TextAlignment.Left;
            m_alignCenter.IsChecked = false;
            m_alignRight.IsChecked = false;
            m_alignJustify.IsChecked = false;
        }
        else
            m_alignLeft.IsChecked = true;
    }
    private void OnAlignCenterClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_alignCenter.IsChecked ?? false)
        {
            TextStyle.TextAlignment = TextAlignment.Center;
            m_alignLeft.IsChecked = false;
            m_alignRight.IsChecked = false;
            m_alignJustify.IsChecked = false;
        }
        else
            m_alignCenter.IsChecked = true;
    }
    private void OnAlignRightClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_alignRight.IsChecked ?? false)
        {
            TextStyle.TextAlignment = TextAlignment.Right;
            m_alignLeft.IsChecked = false;
            m_alignCenter.IsChecked = false;
            m_alignJustify.IsChecked = false;
        }
        else
            m_alignRight.IsChecked = true;
    }
    private void OnAlignJustifyClick(object? sender, RoutedEventArgs eventArgs)
    {
        if (m_alignJustify.IsChecked ?? false)
        {
            TextStyle.TextAlignment = TextAlignment.Justify;
            m_alignLeft.IsChecked = false;
            m_alignCenter.IsChecked = false;
            m_alignRight.IsChecked = false;
        }
        else
            m_alignJustify.IsChecked = true;
    }

    private void OnTextColorPicked(object? sender, Avalonia.Media.Color? color)
    {
        bool invert = !TextStyle.TextColor.IsEmpty && (m_textColorInvert.IsChecked ?? false);
        TextStyle.TextColor = color is { } picked
            ? new LevisColor(Utils.ToDrawingColor(picked), invert)
            : LevisColor.Empty;
    }

    private void OnTextColorInvertClick(object? sender, RoutedEventArgs eventArgs)
    {
        TextStyle.TextColor = new LevisColor(TextStyle.TextColor.Color, m_textColorInvert.IsChecked ?? false);
    }

    private void OnHighlightColorPicked(object? sender, Avalonia.Media.Color? color)
    {
        bool invert = !TextStyle.HighlightColor.IsEmpty && (m_highlightColorInvert.IsChecked ?? false);
        TextStyle.HighlightColor = color is { } picked
            ? new LevisColor(Utils.ToDrawingColor(picked), invert)
            : LevisColor.Empty;
    }

    private void OnHighlightColorInvertClick(object? sender, RoutedEventArgs eventArgs)
    {
        TextStyle.HighlightColor = new LevisColor(TextStyle.HighlightColor.Color, m_highlightColorInvert.IsChecked ?? false);
    }

    public TextStyle TextStyle
    {
        get => GetValue(TextStyleProperty);
        set => SetValue(TextStyleProperty, value);
    }

    private static TextStyle CoerceTextStyle(AvaloniaObject sender, TextStyle? textStyle)
        => textStyle ?? new TextStyle();
}
