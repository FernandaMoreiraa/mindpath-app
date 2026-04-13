// MindPath.Mobile — MockNotificationService.cs
// Implementação mock do serviço de notificações para desenvolvimento e testes
// A implementação real deve usar Plugin.LocalNotification ou similar

using System.Diagnostics;

namespace MindPath.Mobile.Services;

/// <summary>
/// Mock do serviço de notificações. Loga as chamadas e simula permissão concedida.
/// Substitua por implementação real usando Plugin.LocalNotification em produção.
/// </summary>
public sealed class MockNotificationService : INotificationService
{
    private bool _permissionGranted = false;

    public bool IsPermissionGranted => _permissionGranted;

    public Task<bool> RequestPermissionAsync()
    {
        // Em produção: chamar APIs nativas de permissão (iOS/Android)
        Debug.WriteLine("[NotificationService] RequestPermission chamado (mock — retorna true)");
        _permissionGranted = true;
        return Task.FromResult(true);
    }

    public Task ScheduleDailyAdviceAsync(TimeSpan scheduledTime, string title, string message)
    {
        // Em produção: agendar notificação local via Plugin.LocalNotification
        Debug.WriteLine(
            $"[NotificationService] Notificação diária agendada para {scheduledTime:hh\\:mm}" +
            $"\n  Título: {title}" +
            $"\n  Mensagem: {message}");

        // Exemplo de implementação real com Plugin.LocalNotification:
        // var notification = new NotificationRequest
        // {
        //     NotificationId = 1001, // ID fixo para a notificação diária (sobrescreve a anterior)
        //     Title   = title,
        //     Description = message,
        //     Schedule = new NotificationRequestSchedule
        //     {
        //         NotifyTime = DateTime.Today.Add(scheduledTime),
        //         RepeatType = NotificationRepeat.Daily,
        //     }
        // };
        // await LocalNotificationCenter.Current.Show(notification);

        return Task.CompletedTask;
    }

    public Task CancelAllAsync()
    {
        Debug.WriteLine("[NotificationService] CancelAll chamado (mock)");
        // Em produção: LocalNotificationCenter.Current.CancelAll();
        return Task.CompletedTask;
    }

    public Task CancelDailyAdviceAsync()
    {
        Debug.WriteLine("[NotificationService] CancelDailyAdvice chamado (mock — id: 1001)");
        // Em produção: LocalNotificationCenter.Current.Cancel(1001);
        return Task.CompletedTask;
    }
}
