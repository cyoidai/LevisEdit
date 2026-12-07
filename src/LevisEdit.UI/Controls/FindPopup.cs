using System.ComponentModel;
using Avalonia;
using Avalonia.Controls.Primitives;
using Avalonia.Input;
using Avalonia.Interactivity;
using LevisEdit.UI.Mvvm;

namespace LevisEdit.UI.Controls;

public partial class FindPopup : Popup
{
    public FindPopup()
    {
        InitializeComponent();
        m_findTextBox.KeyDown += FontTextBox_OnKeyDown;
        IsOpenProperty.Changed.AddClassHandler<FindPopup>(OnIsOpenChanged);
        SetCurrentValue(FindMatchStateProperty, new FindMatchState());
        SetResultsHeader();
        FindMatchStateProperty.Changed.AddClassHandler<FindPopup>(OnFindMatchStateChanged);
    }

    public static readonly StyledProperty<string> FindTextProperty
        = AvaloniaProperty.Register<FindPopup, string>(nameof(FindText), string.Empty);
    public static readonly StyledProperty<string> ReplaceTextProperty
        = AvaloniaProperty.Register<FindPopup, string>(nameof(ReplaceText), string.Empty);
    public static readonly StyledProperty<bool> MatchCaseProperty
        = AvaloniaProperty.Register<FindPopup, bool>(nameof(MatchCase), false);
    public static readonly StyledProperty<FindMatchState> FindMatchStateProperty
        = AvaloniaProperty.Register<FindPopup, FindMatchState>(nameof(FindMatchState), coerce: CoerceFindMatchState);

    protected override void OnKeyDown(KeyEventArgs e)
    {
        switch (e.Key)
        {
        case Key.Escape:
            IsOpen = false;
            goto handled;
        }
        base.OnKeyDown(e);
        return;
    handled:
        e.Handled = true;
    }

    private void FontTextBox_OnKeyDown(object? sender, KeyEventArgs e)
    {
        switch (e.Key, e.KeyModifiers)
        {
        case (Key.Enter, KeyModifiers.Shift):
            FindMatchState.PreviousInstance();
            goto handled;
        case (Key.Enter, KeyModifiers.None):
            FindMatchState.NextInstance();
            goto handled;
        }
        return;
    handled:
        e.Handled = true;
    }

    private void PreviousInstance_Click(object? sender, RoutedEventArgs e)
    {
        FindMatchState.PreviousInstance();
        e.Handled = true;
    }

    private void NextInstance_Click(object? sender, RoutedEventArgs e)
    {
        FindMatchState.NextInstance();
        e.Handled = true;
    }

    private void SetResultsHeader()
    {
        m_results.Text = FindMatchState.IsEmpty
            ? "No results"
            : $"{FindMatchState.CurrentIndex + 1}/{FindMatchState.Count}";
    }

    private void OnFindMatchStatePropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName == nameof(FindMatchState.CurrentIndex))
            SetResultsHeader();
    }

    private void OnFindMatchStateChanged(FindPopup control, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.OldValue is FindMatchState oldFoundMatches)
            oldFoundMatches.PropertyChanged -= OnFindMatchStatePropertyChanged;
        if (args.NewValue is FindMatchState newFoundMatches)
            newFoundMatches.PropertyChanged += OnFindMatchStatePropertyChanged;
        SetResultsHeader();
    }

    private void OnIsOpenChanged(FindPopup popup, AvaloniaPropertyChangedEventArgs args)
    {
        if (args.NewValue is bool isVisible)
            if (isVisible)
                m_findTextBox.Focus();
    }

    public void FocusFindTextBox()
    {
        m_findTextBox.Focus();
    }

    private void Close(object? sender, RoutedEventArgs e)
    {
        IsOpen = false;
        e.Handled = true;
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

    private static FindMatchState CoerceFindMatchState(AvaloniaObject @object, FindMatchState state)
        => state ?? new FindMatchState();

    public FindMatchState FindMatchState
    {
        get => GetValue(FindMatchStateProperty);
        set => SetValue(FindMatchStateProperty, value);
    }

    public bool MatchCase
    {
        get => GetValue(MatchCaseProperty);
        set => SetValue(MatchCaseProperty, value);
    }
}
