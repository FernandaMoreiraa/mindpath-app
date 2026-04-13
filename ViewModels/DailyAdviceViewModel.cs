// MindPath.Mobile — DailyAdviceViewModel.cs
// ViewModel da Jornada de Evolução Diária
//
// Recebe os scores OCEAN via QueryProperty (formato: "80.5,65.0,55.0,90.0,30.0")
// e usa DailyAdviceService para gerar o conselho personalizado do dia.

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;
using MindPath.Mobile.Services;

using DifficultyLabelHelper = MindPath.Mobile.Models.DifficultyLabel;

namespace MindPath.Mobile.ViewModels;

[QueryProperty(nameof(ScoresParam), "scores")]
public partial class DailyAdviceViewModel : ObservableObject
{
    private readonly IDailyAdviceService   _adviceService;
    private readonly INotificationService  _notificationService;

    public DailyAdviceViewModel(
        IDailyAdviceService  adviceService,
        INotificationService notificationService)
    {
        _adviceService       = adviceService;
        _notificationService = notificationService;
    }

    // ════════════════════════════════════════════════════
    // QUERY PARAMETER — scores OCEAN serializados
    // ════════════════════════════════════════════════════

    private string _scoresParam = string.Empty;
    public string ScoresParam
    {
        get => _scoresParam;
        set
        {
            _scoresParam = value;
            ParseScoresAndLoad(value);
        }
    }

    // ════════════════════════════════════════════════════
    // SCORES RECEBIDOS (percentuais 0-100)
    // ════════════════════════════════════════════════════

    [ObservableProperty] private double _opennessPercent;
    [ObservableProperty] private double _conscientiousnessPercent;
    [ObservableProperty] private double _extraversionPercent;
    [ObservableProperty] private double _agreeablenessPercent;
    [ObservableProperty] private double _neuroticismPercent;

    // ════════════════════════════════════════════════════
    // CONSELHO DO DIA
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    private string _adviceTitle = "Carregando...";

    [ObservableProperty]
    private string _adviceSubtitle = string.Empty;

    [ObservableProperty]
    private string _adviceDescription = string.Empty;

    [ObservableProperty]
    private string _challengeText = string.Empty;

    [ObservableProperty]
    private string _categoryLabel = string.Empty;

    [ObservableProperty]
    private string _categoryIcon = "🌱";

    [ObservableProperty]
    private string _difficultyText = string.Empty;

    [ObservableProperty]
    private PersonalityTrait _focusTrait = PersonalityTrait.Openness;

    // ════════════════════════════════════════════════════
    // ESTADO DE UI
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    private bool _isChallengeCompleted = false;

    [ObservableProperty]
    private bool _notificationsEnabled = false;

    [ObservableProperty]
    private bool _isLoading = true;

    /// <summary>Data de hoje formatada para exibição.</summary>
    public string TodayLabel =>
        DateTime.Today.ToString("dddd, dd 'de' MMMM", new System.Globalization.CultureInfo("pt-BR"));

    /// <summary>
    /// Rótulo de sequência — dias consecutivos de uso.
    /// Simplificado: usa preferências locais. Implementação completa usa Firestore.
    /// </summary>
    public string StreakLabel
    {
        get
        {
            int streak = Preferences.Get("daily_streak", 1);
            return streak == 1 ? "1 dia de jornada 🔥" : $"{streak} dias de jornada 🔥";
        }
    }

    // ════════════════════════════════════════════════════
    // COMANDOS
    // ════════════════════════════════════════════════════

    [RelayCommand]
    private void CompleteChallenge()
    {
        if (IsChallengeCompleted) return;

        IsChallengeCompleted = true;

        // Incrementa streak local
        int today       = DateTime.Today.DayOfYear;
        int lastDayDone = Preferences.Get("last_challenge_day", -1);
        int streak      = Preferences.Get("daily_streak", 0);

        if (lastDayDone == today - 1)
            streak++; // Dia consecutivo
        else if (lastDayDone != today)
            streak = 1; // Reset (pulou um dia)

        Preferences.Set("daily_streak", streak);
        Preferences.Set("last_challenge_day", today);

        OnPropertyChanged(nameof(StreakLabel));
    }

    [RelayCommand]
    private async Task ToggleNotificationsAsync()
    {
        if (!NotificationsEnabled)
        {
            bool granted = await _notificationService.RequestPermissionAsync();
            if (!granted) return;

            await _notificationService.ScheduleDailyAdviceAsync(
                scheduledTime: new TimeSpan(8, 0, 0), // 08:00
                title:         "Sua Dica do Dia 🌱",
                message:       AdviceTitle);

            NotificationsEnabled = true;
        }
        else
        {
            await _notificationService.CancelDailyAdviceAsync();
            NotificationsEnabled = false;
        }
    }

    [RelayCommand]
    private async Task ShareAdviceAsync()
    {
        var text =
            $"✨ Minha Jornada MindPath de Hoje\n\n" +
            $"📌 {AdviceTitle}\n\n" +
            $"💡 {AdviceDescription}\n\n" +
            $"🎯 Desafio: {ChallengeText}\n\n" +
            $"Experimente também no MindPath 🧠";

        await Share.RequestAsync(new ShareTextRequest
        {
            Text  = text,
            Title = "Minha Dica do Dia"
        });
    }

    [RelayCommand]
    private async Task GoBackAsync()
        => await Shell.Current.GoToAsync("..");

    // ════════════════════════════════════════════════════
    // PRIVADO — PARSEAR SCORES E CARREGAR CONSELHO
    // ════════════════════════════════════════════════════

    private void ParseScoresAndLoad(string scoresParam)
    {
        IsLoading = true;

        try
        {
            // Formato esperado: "80.5,65.0,55.0,90.0,30.0" (O,C,E,A,N)
            var parts = scoresParam.Split(',');

            if (parts.Length == 5 &&
                double.TryParse(parts[0], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var o) &&
                double.TryParse(parts[1], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var c) &&
                double.TryParse(parts[2], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var e) &&
                double.TryParse(parts[3], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var a) &&
                double.TryParse(parts[4], System.Globalization.NumberStyles.Float,
                    System.Globalization.CultureInfo.InvariantCulture, out var n))
            {
                OpennessPercent          = o;
                ConscientiousnessPercent = c;
                ExtraversionPercent      = e;
                AgreeablenessPercent     = a;
                NeuroticismPercent       = n;
            }

            LoadAdvice();
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"[DailyAdviceVM] ParseScores error: {ex}");
            LoadFallbackAdvice();
        }
        finally
        {
            IsLoading = false;
        }
    }

    private void LoadAdvice()
    {
        var summary = new PersonalityResultSummary(
            ResultId:               "local",
            CreatedAt:              DateTime.Today,
            OpennessScore:          OpennessPercent,
            ConscientiousnessScore: ConscientiousnessPercent,
            ExtraversionScore:      ExtraversionPercent,
            AgreeablenessScore:     AgreeablenessPercent,
            NeuroticismScore:       NeuroticismPercent);

        var advice = _adviceService.GetTodayAdvice(summary);
        ApplyAdvice(advice);
    }

    private void LoadFallbackAdvice()
    {
        // Se os scores não chegaram ainda, usa Openness como padrão
        var fallback = _adviceService.GetAdviceForTrait(PersonalityTrait.Openness, 1)[0];
        ApplyAdvice(fallback);
    }

    private void ApplyAdvice(DailyAdvice advice)
    {
        AdviceTitle       = advice.Title;
        AdviceSubtitle    = advice.Subtitle;
        AdviceDescription = advice.Description;
        ChallengeText     = advice.Challenge;
        CategoryLabel     = advice.Category;
        CategoryIcon      = advice.CategoryIcon;
        DifficultyText    = DifficultyLabelHelper.From(advice.Difficulty);
        FocusTrait        = advice.FocusTrait;

        // Verifica se o desafio de hoje já foi concluído
        int today       = DateTime.Today.DayOfYear;
        int lastDayDone = Preferences.Get("last_challenge_day", -1);
        IsChallengeCompleted = lastDayDone == today;

        // Verifica estado de notificações
        NotificationsEnabled = _notificationService.IsPermissionGranted &&
                               Preferences.Get("notifications_enabled", false);
    }
}
