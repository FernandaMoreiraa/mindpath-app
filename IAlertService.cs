// MindPath.Mobile — IAlertService.cs
// Pasta: Services/
// Abstrai os alertas nativos para permitir mock em testes

namespace MindPath.Mobile.Services;

public interface IAlertService
{
    Task ShowAlertAsync(string title, string message, string cancel = "OK");
    Task<bool> ShowConfirmAsync(string title, string message, string accept = "Sim", string cancel = "Não");
}

public sealed class AlertService : IAlertService
{
    public Task ShowAlertAsync(string title, string message, string cancel = "OK")
        => Shell.Current.DisplayAlert(title, message, cancel);

    public Task<bool> ShowConfirmAsync(string title, string message, string accept = "Sim", string cancel = "Não")
        => Shell.Current.DisplayAlert(title, message, accept, cancel);
}
