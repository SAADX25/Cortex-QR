using System;
using System.Threading.Tasks;
using CortexQR.Models;

namespace CortexQR.Services.Interfaces;

public interface IDialogService
{
    event EventHandler<ToastMessage>? ToastRequested;

    void ShowToast(string message, ToastTone tone = ToastTone.Info, string? actionLabel = null, Action? onAction = null);
    Task ShowMessageAsync(string title, string message, ToastTone tone = ToastTone.Info);
    Task<bool> ConfirmAsync(string title, string message, string confirmLabel = "Confirm", bool isDanger = false, string? highlightItem = null);
    Task<string?> PromptTextAsync(string title, string label, string placeholder, string? defaultValue = null, string confirmLabel = "Save");
}
