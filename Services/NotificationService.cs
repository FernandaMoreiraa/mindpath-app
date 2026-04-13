// MindPath.Mobile — NotificationService.cs
// Implementação real do serviço de notificações locais via Plugin.LocalNotification
// Funciona em Android (AlarmManager) e iOS (UNUserNotificationCenter)

using Plugin.LocalNotification;

namespace MindPath.Mobile.Services;

/// <summary>
/// Serviço real de notificações locais diárias.
/// Usa Plugin.LocalNotification (multiplataforma: Android + iOS).
/// </summary>
public sealed class NotificationService : INotificationService
{
    // ID fixo para a notificação diária (sobrescreve anterior ao reagendar)
    private const int DailyAdviceNotificationId = 1001;

    private bool _permissionGranted = false;

    public bool IsPermissionGranted => _permissionGranted;

    public async Task<bool> RequestPermissionAsync()
    {
        _permissionGranted = await LocalNotificationCenter.Current.RequestNotificationPermissionAsync();
        return _permissionGranted;
    }

    public async Task ScheduleDailyAdviceAsync(TimeSpan scheduledTime, string title, string message)
    {
        // Cancela notificação anterior para evitar duplicatas
        LocalNotificationCenter.Current.Cancel(DailyAdviceNotificationId);

        // Calcula o próximo horário de disparo
        var now     = DateTime.Now;
        var trigger = DateTime.Today.Add(scheduledTime);
        if (trigger <= now)
            trigger = trigger.AddDays(1); // Se o horário já passou hoje, agenda para amanhã

        var notification = new NotificationRequest
        {
            NotificationId = DailyAdviceNotificationId,
            Title          = title,
            Description    = message,
            BadgeNumber    = 1,
            Schedule = new NotificationRequestSchedule
            {
                NotifyTime = trigger,
                RepeatType = NotificationRepeat.Daily,
            },
#if ANDROID
            Android = new Plugin.LocalNotification.AndroidOption.AndroidOptions
            {
                ChannelId = "mindpath_daily",
                Priority  = Plugin.LocalNotification.AndroidOption.AndroidNotificationPriority.High,
                Color     = new Plugin.LocalNotification.AndroidOption.AndroidColor(107, 92, 231),
            }
#endif
        };

        await LocalNotificationCenter.Current.Show(notification);

        // Salva preferência local
        Preferences.Set("notifications_enabled", true);
        Preferences.Set("notification_time", scheduledTime.TotalMinutes);
    }

    public Task CancelAllAsync()
    {
        LocalNotificationCenter.Current.CancelAll();
        Preferences.Set("notifications_enabled", false);
        return Task.CompletedTask;
    }

    public Task CancelDailyAdviceAsync()
    {
        LocalNotificationCenter.Current.Cancel(DailyAdviceNotificationId);
        Preferences.Set("notifications_enabled", false);
        return Task.CompletedTask;
    }
}
