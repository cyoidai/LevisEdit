namespace LevisEdit.Shell.UI.ViewModels;

/// <summary>
/// This class provides a shorthand interface for informing the user, asking
/// questions, as well as receiving a response. This class cannot be
/// instantiated directly, use the static factories provided instead.
/// </summary>
public class MessageDialogViewModel : ViewModelBase
{
    private readonly string _title;
    private readonly string _message;
    private readonly Severity _severity;
    private readonly StandardButton _buttons;
    private readonly StandardButton? _defaultButton;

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
    /// <param name="message">DIalog message content</param>
    /// <param name="buttons">
    /// User-clickable buttons that should be present.
    /// </param>
    /// <param name="defaultButton">
    /// Default button to return when the user hits enter/return on the dialog.
    /// Note that closing the dialog or pressing escape still returns null.
    /// </param>
    protected MessageDialogViewModel(Severity severity, string title, string message
        , StandardButton buttons, StandardButton defaultButton)
    {
        _severity = severity;
        _title = title;
        _message = message;
        _buttons = buttons;
        _defaultButton = defaultButton;
    }

    public string Title => _title;
    public string Message => _message;
    public Severity MessageSeverity => _severity;
    public StandardButton Buttons => _buttons;
    public StandardButton? DefaultButton => _defaultButton;

    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Information(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Information("Information", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Question(string message, StandardButton buttons = StandardButton.Yes | StandardButton.No, StandardButton defaultButton = StandardButton.Yes)
        => Question("Question", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Warning(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Warning("Warning", message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Error(string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => Error("Error", message, buttons, defaultButton);

    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Information(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(Severity.Information, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Question(string title, string message, StandardButton buttons = StandardButton.Yes | StandardButton.No, StandardButton defaultButton = StandardButton.Yes)
        => new(Severity.Question, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Warning(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(Severity.Warning, title, message, buttons, defaultButton);
    /// <inheritdoc cref="MessageDialogViewModel(Severity, string, string, StandardButton, StandardButton)" />
    public static MessageDialogViewModel Error(string title, string message, StandardButton buttons = StandardButton.Ok, StandardButton defaultButton = StandardButton.Ok)
        => new(Severity.Error, title, message, buttons, defaultButton);

    public enum StandardButton
    {
        Ok = 1 << 1,
        Yes = 1 << 2,
        Save = 1 << 3,
        SaveAll = 1 << 4,
        No = 1 << 5,
        Discard = 1 << 6,
        Cancel = 1 << 7,
        Overwrite = 1 << 8,
        Reload = 1 << 9,
    }

    public enum Severity
    {
        None,
        Information,
        Question,
        Warning,
        Error
    }
}
