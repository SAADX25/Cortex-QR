using System;
using System.Threading.Tasks;
using System.Windows;
using CortexQR.Models;
using CortexQR.Services.Interfaces;
using CortexQR.Views.Dialogs;
using MaterialDesignThemes.Wpf;

namespace CortexQR.Services;

public sealed class DialogService : IDialogService
{
    private const string RootDialogIdentifier = "RootDialog";

    public event EventHandler<ToastMessage>? ToastRequested;

    public void ShowToast(string message, ToastTone tone = ToastTone.Info, string? actionLabel = null, Action? onAction = null)
    {
        var toast = new ToastMessage(message, tone, actionLabel, onAction);
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            ToastRequested?.Invoke(this, toast);
        else
            dispatcher.BeginInvoke(() => ToastRequested?.Invoke(this, toast));
    }

    public async Task ShowMessageAsync(string title, string message, ToastTone tone = ToastTone.Info)
    {
        await RunOnUiThreadAsync(async () =>
        {
            try
            {
                var view = new MessageDialogView(title, message, tone);
                await DialogHost.Show(view, RootDialogIdentifier);
            }
            catch
            {
                MessageBoxImage icon = tone switch
                {
                    ToastTone.Warning => MessageBoxImage.Warning,
                    ToastTone.Error => MessageBoxImage.Error,
                    _ => MessageBoxImage.Information
                };
                MessageBox.Show(message, title, MessageBoxButton.OK, icon);
            }
        });
    }

    public async Task<bool> ConfirmAsync(string title, string message, string confirmLabel = "Confirm", bool isDanger = false, string? highlightItem = null)
    {
        return await RunOnUiThreadAsync(async () =>
        {
            try
            {
                var view = new ConfirmDialogView(title, message, confirmLabel, isDanger, highlightItem);
                object? result = await DialogHost.Show(view, RootDialogIdentifier);
                return result is bool confirmed && confirmed;
            }
            catch
            {
                return MessageBox.Show(message, title, MessageBoxButton.YesNo, MessageBoxImage.Question) == MessageBoxResult.Yes;
            }
        });
    }

    public async Task<string?> PromptTextAsync(string title, string label, string placeholder, string? defaultValue = null, string confirmLabel = "Save")
    {
        return await RunOnUiThreadAsync(async () =>
        {
            var view = new InputPromptDialogView(title, label, placeholder, defaultValue, confirmLabel);
            object? result = await DialogHost.Show(view, RootDialogIdentifier);
            if (result is string text && !string.IsNullOrWhiteSpace(text))
                return text.Trim();

            return null;
        });
    }

    private static async Task RunOnUiThreadAsync(Func<Task> action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
        {
            await action();
            return;
        }

        await dispatcher.InvokeAsync(action).Task.Unwrap();
    }

    private static async Task<T> RunOnUiThreadAsync<T>(Func<Task<T>> action)
    {
        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher == null || dispatcher.CheckAccess())
            return await action();

        return await dispatcher.InvokeAsync(action).Task.Unwrap();
    }
}
