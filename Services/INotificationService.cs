// MindPath.Mobile — INotificationService.cs
// Interface do serviço de notificações push locais para a Jornada Diária

namespace MindPath.Mobile.Services;

/// <summary>
/// Abstração para notificações push locais.
/// Implementação real usa Plugin.LocalNotification (iOS) ou AlarmManager (Android).
/// Mock usada em desenvolvimento e testes.
/// </summary>
public interface INotificationService
{
    /// <summary>Indica se o usuário concedeu permissão de notificação.</summary>
    bool IsPermissionGranted { get; }

    /// <summary>
    /// Solicita permissão ao sistema operacional para enviar notificações.
    /// Retorna true se concedida, false se negada.
    /// </summary>
    Task<bool> RequestPermissionAsync();

    /// <summary>
    /// Agenda a notificação diária de "Dica do Dia" para um horário fixo.
    /// Substitui qualquer notificação diária anterior.
    /// </summary>
    /// <param name="scheduledTime">Horário desejado (ex: 08:00).</param>
    /// <param name="title">Título da notificação.</param>
    /// <param name="message">Corpo da notificação (texto do desafio).</param>
    Task ScheduleDailyAdviceAsync(TimeSpan scheduledTime, string title, string message);

    /// <summary>Cancela todas as notificações agendadas pelo app.</summary>
    Task CancelAllAsync();

    /// <summary>
    /// Cancela apenas a notificação diária de "Dica do Dia".
    /// </summary>
    Task CancelDailyAdviceAsync();
}
