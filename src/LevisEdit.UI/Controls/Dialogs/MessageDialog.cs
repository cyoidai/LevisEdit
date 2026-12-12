using Avalonia;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using LevisEdit.UI.Controls.Base;

namespace LevisEdit.UI.Controls.Dialogs;

/// <summary>
/// This class provides a shorthand interface for informing the user, asking
/// questions, as well as receiving a response. This class cannot be
/// instantiated directly, use the static factories provided instead.
/// </summary>
public partial class MessageDialog : DialogBase
{
    public MessageDialog()
        : this(MessageSeverity.None, "Dialog", string.Empty, StandardButton.Ok, StandardButton.Ok)
    {}

    /// <summary>
    /// Creates a message dialog. When a button is clicked, the dialog is closed
    /// and that button is returned as the window's result. If the window was
    /// closed by the user without clicking a button, then its result is null.
    /// </summary>
    /// <param name="severity">
    /// Severity of the dialog. This only changes the visual appearance of the
    /// dialog.
    /// </param>
    /// <param name="title">Dialog window title</param>
    /// <param name="message">Dialog message content</param>
    /// <param name="buttons">
    /// User-clickable buttons that should be present.
    /// </param>
    /// <param name="defaultButton">
    /// Default button to return when the user hits enter/return on the dialog.
    /// Note that closing the dialog or pressing escape still returns null.
    /// </param>
    protected MessageDialog(MessageSeverity severity, string title, string message
        , StandardButton buttons, StandardButton defaultButton)
    {
        InitializeComponent();
        Severity = severity;
        Title = title;
        Message = message;
        Buttons = buttons;
        DefaultButton = defaultButton;
        PopulateActions();
        m_icon.Data = GetIcon(Severity);
        SeverityProperty.Changed.AddClassHandler<MessageDialog>(OnSeverityChanged);
        ButtonsProperty.Changed.AddClassHandler<MessageDialog>(OnButtonsChanged);
    }

    public static readonly StyledProperty<MessageSeverity> SeverityProperty
        = AvaloniaProperty.Register<MessageDialog, MessageSeverity>(
            nameof(Severity), MessageSeverity.None);
    public static readonly StyledProperty<string?> MessageProperty
        = AvaloniaProperty.Register<MessageDialog, string?>(nameof(Message));
    public static readonly StyledProperty<StandardButton> ButtonsProperty
        = AvaloniaProperty.Register<MessageDialog, StandardButton>(
            nameof(Buttons), StandardButton.None);
    public static readonly StyledProperty<StandardButton> DefaultButtonProperty
        = AvaloniaProperty.Register<MessageDialog, StandardButton>(
            nameof(DefaultButton), StandardButton.None);

    public MessageSeverity Severity
    {
        get => GetValue(SeverityProperty);
        set => SetValue(SeverityProperty, value);
    }
    public string? Message
    {
        get => GetValue(MessageProperty);
        set => SetValue(MessageProperty, value);
    }
    public StandardButton Buttons
    {
        get => GetValue(ButtonsProperty);
        set => SetValue(ButtonsProperty, value);
    }
    public StandardButton DefaultButton
    {
        get => GetValue(DefaultButtonProperty);
        set => SetValue(DefaultButtonProperty, value);
    }

    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Information(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Information("Information", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Question(string message, StandardButton buttons = StandardButton.Yes | StandardButton.No, StandardButton defaultButton = StandardButton.Yes)
        => Question("Question", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Warning(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Warning("Warning", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Error(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Error("Error", message, buttons, defaultButton);

    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Information(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(MessageSeverity.Information, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Question(string title, string message, StandardButton buttons = StandardButton.Yes | StandardButton.No, StandardButton defaultButton = StandardButton.Yes)
        => new(MessageSeverity.Question, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Warning(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(MessageSeverity.Warning, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialog(MessageSeverity, string, string, StandardButton, StandardButton)" />
    public static MessageDialog Error(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(MessageSeverity.Error, title, message, buttons, defaultButton);

    public enum StandardButton
    {
        None = 0,
        Ok = 1 << 0,
        Yes = 1 << 1,
        Save = 1 << 2,
        SaveAll = 1 << 3,
        No = 1 << 4,
        Discard = 1 << 5,
        Cancel = 1 << 6,
        Overwrite = 1 << 7,
        Reload = 1 << 8,
    }

    public enum MessageSeverity
    {
        None,
        Information,
        Question,
        Warning,
        Error
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close(null);
        if (e.Key == Key.Enter)
            Close(DefaultButton);
        base.OnKeyUp(e);
    }

    private void OnSeverityChanged(MessageDialog control, AvaloniaPropertyChangedEventArgs eventArgs)
        => m_icon.Data = GetIcon(Severity);
    private void OnButtonsChanged(MessageDialog control, AvaloniaPropertyChangedEventArgs eventArgs)
        => PopulateActions();

    private void PopulateActions()
    {
        m_buttons.Children.Clear();

        if ((Buttons & StandardButton.Ok) != 0)
        {
            Button btn = new(){ Content = "OK" };
            btn.Click += (o, e) => Close(StandardButton.Ok);
            m_buttons.Children.Add(btn);
        }
        if ((Buttons & StandardButton.Yes) != 0)
        {
            Button btn = new() { Content = "Yes" };
            btn.Click += (o, e) => Close(StandardButton.Yes);
            m_buttons.Children.Add(btn);
        }
        if ((Buttons & StandardButton.Save) != 0)
        {
            Button btn = new() { Content = "Save" };
            btn.Click += (o, e) => Close(StandardButton.Save);
            m_buttons.Children.Add(btn);
        }
        if ((Buttons & StandardButton.SaveAll) != 0)
        {
            Button btn = new() { Content = "Save All" };
            btn.Click += (o, e) => Close(StandardButton.SaveAll);
            m_buttons.Children.Add(btn);
        }

        if ((Buttons & StandardButton.No) != 0)
        {
            Button btn = new() { Content = "No" };
            btn.Click += (o, e) => Close(StandardButton.No);
            m_buttons.Children.Add(btn);
        }
        if ((Buttons & StandardButton.Discard) != 0)
        {
            Button btn = new() { Content = "Discard" };
            btn.Click += (o, e) => Close(StandardButton.Discard);
            m_buttons.Children.Add(btn);
        }

        if ((Buttons & StandardButton.Overwrite) != 0)
        {
            Button btn = new() { Content = "Overwrite" };
            btn.Click += (o, e) => Close(StandardButton.Overwrite);
            m_buttons.Children.Add(btn);
        }

        if ((Buttons & StandardButton.Reload) != 0)
        {
            Button btn = new() { Content = "Reload" };
            btn.Click += (o, e) => Close(StandardButton.Reload);
            m_buttons.Children.Add(btn);
        }

        if ((Buttons & StandardButton.Cancel) != 0)
        {
            Button btn = new() { Content = "Cancel" };
            btn.Click += (o, e) => Close(StandardButton.Cancel);
            m_buttons.Children.Add(btn);
        }
    }

    private StreamGeometry? GetIcon(MessageSeverity severity)
    {
        return severity switch
        {
            MessageSeverity.Information => (StreamGeometry?)this.FindResource("mui_Info"),
            MessageSeverity.Question => (StreamGeometry?)this.FindResource("mui_Question"),
            MessageSeverity.Warning => (StreamGeometry?)this.FindResource("mui_WarningRounded"),
            MessageSeverity.Error => (StreamGeometry?)this.FindResource("mui_Error"),
            _ => null
        };
    }
}
