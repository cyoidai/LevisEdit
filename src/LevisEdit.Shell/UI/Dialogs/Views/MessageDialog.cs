using System;
using Avalonia.Controls;
using Avalonia.Input;
using Avalonia.Media;
using LevisEdit.Shell.UI.Base;
using LevisEdit.Shell.UI.ViewModels;

namespace LevisEdit.Shell.UI.Views;

public partial class MessageDialog : DialogBase
{
    private MessageDialogViewModel? VM => DataContext as MessageDialogViewModel;
    private readonly PathIcon _icon;
    private readonly StackPanel _buttons;

    public MessageDialog()
    {
        InitializeComponent();
        _icon = this.GetControl<PathIcon>("icon");
        _buttons = this.GetControl<StackPanel>("buttons");
    }

    protected override void OnDataContextChanged(EventArgs e)
    {
        if (VM is not null)
        {
            _icon.Data = ObtainIcon(VM.MessageSeverity);
            PopulateActions();
        }
        base.OnDataContextChanged(e);
    }

    protected override void OnKeyUp(KeyEventArgs e)
    {
        if (e.Key == Key.Escape)
            Close(null);
        if (e.Key == Key.Enter)
            Close(VM?.DefaultButton);
        base.OnKeyUp(e);
    }

    private void PopulateActions()
    {
        _buttons.Children.Clear();
        if (VM is null) return;

        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Ok) > 0)
        {
            Button btn = new(){ Content = "OK" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Ok);
            _buttons.Children.Add(btn);
        }
        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Yes) > 0)
        {
            Button btn = new() { Content = "Yes" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Yes);
            _buttons.Children.Add(btn);
        }
        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Save) > 0)
        {
            Button btn = new() { Content = "Save" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Save);
            _buttons.Children.Add(btn);
        }
        if ((VM.Buttons & MessageDialogViewModel.StandardButton.SaveAll) > 0)
        {
            Button btn = new() { Content = "Save All" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.SaveAll);
            _buttons.Children.Add(btn);
        }

        if ((VM.Buttons & MessageDialogViewModel.StandardButton.No) > 0)
        {
            Button btn = new() { Content = "No" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.No);
            _buttons.Children.Add(btn);
        }
        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Discard) > 0)
        {
            Button btn = new() { Content = "Discard" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Discard);
            _buttons.Children.Add(btn);
        }

        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Overwrite) > 0)
        {
            Button btn = new() { Content = "Overwrite" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Overwrite);
            _buttons.Children.Add(btn);
        }

        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Reload) > 0)
        {
            Button btn = new() { Content = "Reload" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Reload);
            _buttons.Children.Add(btn);
        }

        if ((VM.Buttons & MessageDialogViewModel.StandardButton.Cancel) > 0)
        {
            Button btn = new() { Content = "Cancel" };
            btn.Click += (o, e) => Close(MessageDialogViewModel.StandardButton.Cancel);
            _buttons.Children.Add(btn);
        }
    }

    private StreamGeometry? ObtainIcon(MessageDialogViewModel.Severity severity)
    {
        return severity switch
        {
            MessageDialogViewModel.Severity.Information => (StreamGeometry?)this.FindResource("mui_Info"),
            MessageDialogViewModel.Severity.Question => (StreamGeometry?)this.FindResource("mui_Question"),
            MessageDialogViewModel.Severity.Warning => (StreamGeometry?)this.FindResource("mui_WarningRounded"),
            MessageDialogViewModel.Severity.Error => (StreamGeometry?)this.FindResource("mui_Error"),
            _ => null
        };
    }
}
