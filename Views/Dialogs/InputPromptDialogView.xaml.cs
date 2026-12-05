using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Views.Dialogs;

public partial class InputPromptDialogView : UserControl
{
    public InputPromptDialogView(string title, string label, string placeholder, string? defaultValue, string confirmLabel)
    {
        InitializeComponent();
        TitleText.Text = title;
        FieldLabelText.Text = label;
        InputBox.Tag = placeholder;
        InputBox.Text = defaultValue ?? string.Empty;
        ConfirmButton.Content = confirmLabel;

        Loaded += (_, _) =>
        {
            InputBox.Focus();
            InputBox.SelectAll();
        };
    }

    private void ConfirmButton_Click(object sender, RoutedEventArgs e)
    {
        Submit();
    }

    private void CancelButton_Click(object sender, RoutedEventArgs e)
    {
        DialogHost.CloseDialogCommand.Execute(null, this);
    }

    private void InputBox_KeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
            Submit();
        else if (e.Key == Key.Escape)
            DialogHost.CloseDialogCommand.Execute(null, this);
    }

    private void Submit()
    {
        string trimmed = InputBox.Text.Trim();
        if (string.IsNullOrWhiteSpace(trimmed))
            return;

        DialogHost.CloseDialogCommand.Execute(trimmed, this);
    }
}
