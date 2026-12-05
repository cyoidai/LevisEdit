using System.Windows.Input;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;

namespace LevisEdit.UI.Controls;

public partial class FindPopup : Popup
{
    public FindPopup()
    {
        InitializeComponent();
        m_findTextBox.KeyDown += FontTextBox_OnKeyDown;
    }

    public static readonly StyledProperty<string> FindTextProperty
        = AvaloniaProperty.Register<FindPopup, string>(nameof(FindText), string.Empty);
    public static readonly StyledProperty<string> ReplaceTextProperty
        = AvaloniaProperty.Register<FindPopup, string>(nameof(ReplaceText), string.Empty);
    public static readonly StyledProperty<bool> MatchCaseProperty
        = AvaloniaProperty.Register<FindPopup, bool>(nameof(MatchCase), false);
    public static readonly StyledProperty<ICommand?> PreviousInstanceProperty
        = AvaloniaProperty.Register<FindPopup, ICommand?>(nameof(PreviousInstance));
    public static readonly StyledProperty<ICommand?> NextInstanceProperty
        = AvaloniaProperty.Register<FindPopup, ICommand?>(nameof(NextInstance));

    private void FontTextBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            if (NextInstance is not null)
                if (NextInstance.CanExecute(null))
                {
                    NextInstance.Execute(null);
                    e.Handled = true;
                }
    }

    private void OnPreviousInstance(object? sender, RoutedEventArgs e)
    {
        if (PreviousInstance is not null)
            if (PreviousInstance.CanExecute(null))
            {
                PreviousInstance.Execute(null);
                e.Handled = true;
            }
    }

    private void OnNextInstance(object? sender, RoutedEventArgs e)
    {
        if (NextInstance is not null)
            if (NextInstance.CanExecute(null))
            {
                NextInstance.Execute(null);
                e.Handled = true;
            }
    }

    public void FocusFindTextBox()
    {
        m_findTextBox.Focus();
    }

    private void Close(object? sender, RoutedEventArgs e)
    {
        IsOpen = false;
    }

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

    public ICommand? PreviousInstance
    {
        get => GetValue(PreviousInstanceProperty);
        set => SetValue(PreviousInstanceProperty, value);
    }

    public ICommand? NextInstance
    {
        get => GetValue(NextInstanceProperty);
        set => SetValue(NextInstanceProperty, value);
    }
}
