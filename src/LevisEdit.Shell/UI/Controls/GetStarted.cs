using System.Windows.Input;
using Avalonia;
using Avalonia.Controls;
using Avalonia.Interactivity;

namespace LevisEdit.Shell.UI.Controls;

public partial class GetStarted : UserControl
{
    public GetStarted()
    {
        InitializeComponent();
    }

    public static readonly StyledProperty<ICommand?> NewDocumentProperty
        = AvaloniaProperty.Register<GetStarted, ICommand?>(nameof(NewDocument));
    public static readonly StyledProperty<ICommand?> OpenDocumentProperty
        = AvaloniaProperty.Register<GetStarted, ICommand?>(nameof(OpenDocument));

    private void OnNewDocumentClicked(object? sender, RoutedEventArgs eventArgs)
    {
        if (NewDocument is not null)
            if (NewDocument.CanExecute(null))
                NewDocument.Execute(null);
    }
    private void OnOpenDocumentClicked(object? sender, RoutedEventArgs eventArgs)
    {
        if (OpenDocument is not null)
            if (OpenDocument.CanExecute(null))
                OpenDocument.Execute(null);
    }

    public ICommand? NewDocument
    {
        get => GetValue(NewDocumentProperty);
        set => SetValue(NewDocumentProperty, value);
    }

    public ICommand? OpenDocument
    {
        get => GetValue(OpenDocumentProperty);
        set => SetValue(OpenDocumentProperty, value);
    }
}
