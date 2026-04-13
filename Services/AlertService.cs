// MindPath.Mobile — AlertService.cs
// Abstrai chamadas de alerta nativo para que ViewModels não dependam de Shell/Application diretamente

namespace MindPath.Mobile.Services;

/// <summary>
/// Exibe alertas nativos (iOS UIAlertController / Android AlertDialog).
/// </summary>
public interface IAlertService
{
    Task ShowAlertAsync(string title, string message, string cancel = "OK");
    Task<bool> ShowConfirmAsync(string title, string message, string accept = "Sim", string cancel = "Não");
}

public sealed class AlertService : IAlertService
{
    public Task ShowAlertAsync(string title, string message, string cancel = "OK")
        => Application.Current!.MainPage!.DisplayAlert(title, message, cancel);

    public Task<bool> ShowConfirmAsync(string title, string message, string accept = "Sim", string cancel = "Não")
        => Application.Current!.MainPage!.DisplayAlert(title, message, accept, cancel);
}
