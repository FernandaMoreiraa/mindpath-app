// MindPath.Mobile — PersonalityResultViewModel.cs
// ViewModel da tela de resultado do Teste de Personalidade (Big Five)
//
// Melhorias de produção:
//   • Retry com backoff exponencial (3 tentativas)
//   • Empty state explícito (IsEmpty)
//   • Cálculo de perfil arquetípico (ProfileTitle / ProfileDescription)
//   • Scores expostos em 0-1 (spider chart) e 0-100 (barras de progresso)
//   • Navegação para Jornada Diária com scores serializados

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.ViewModels;

[QueryProperty(nameof(ResultId), "resultId")]
public partial class PersonalityResultViewModel : ObservableObject
{
    private readonly IPersonalityRepository _repository;

    // ─── Número máximo de tentativas em caso de falha de rede
    private const int MaxRetries = 3;

    public PersonalityResultViewModel(IPersonalityRepository repository)
        => _repository = repository;

    // ════════════════════════════════════════════════════
    // ESTADO DE NAVEGAÇÃO
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    private string _resultId = string.Empty;

    // ════════════════════════════════════════════════════
    // ESTADO DA UI
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    private bool _isLoading = true;

    [ObservableProperty]
    private bool _hasError = false;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private bool _isEmpty = false;

    // ════════════════════════════════════════════════════
    // SCORES OCEAN — percentuais 0-100 (para barras e compartilhamento)
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoresArray))]
    private double _opennessPercent = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoresArray))]
    private double _conscientiousnessPercent = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoresArray))]
    private double _extraversionPercent = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoresArray))]
    private double _agreeablenessPercent = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ScoresArray))]
    private double _neuroticismPercent = 0;

    // ════════════════════════════════════════════════════
    // SCORES NORMALIZADOS 0-1 (para o spider chart SkiaSharp)
    // ════════════════════════════════════════════════════

    public float OpennessScore          => (float)(OpennessPercent          / 100.0);
    public float ConscientiousnessScore => (float)(ConscientiousnessPercent / 100.0);
    public float ExtraversionScore      => (float)(ExtraversionPercent      / 100.0);
    public float AgreeablenessScore     => (float)(AgreeablenessPercent     / 100.0);
    public float NeuroticismScore       => (float)(NeuroticismPercent       / 100.0);

    /// <summary>Array na ordem OCEAN para o spider chart.</summary>
    public float[] ScoresArray =>
    [
        OpennessScore,
        ConscientiousnessScore,
        ExtraversionScore,
        AgreeablenessScore,
        NeuroticismScore
    ];

    // ════════════════════════════════════════════════════
    // PERFIL ARQUETÍPICO (calculado após carregamento)
    // ════════════════════════════════════════════════════

    [ObservableProperty]
    private string _profileTitle = string.Empty;

    [ObservableProperty]
    private string _profileDescription = string.Empty;

    [ObservableProperty]
    private string _profileEmoji = "🧠";

    // ════════════════════════════════════════════════════
    // INICIALIZAÇÃO COM RETRY EXPONENCIAL
    // ════════════════════════════════════════════════════

    [RelayCommand]
    public async Task InitializeAsync()
    {
        IsLoading = true;
        HasError  = false;
        IsEmpty   = false;

        for (int attempt = 1; attempt <= MaxRetries; attempt++)
        {
            try
            {
                var result = await _repository.GetHistoryAsync(limit: 1);

                if (!result.IsSuccess)
                {
                    // Última tentativa → exibe erro
                    if (attempt == MaxRetries)
                    {
                        HasError     = true;
                        ErrorMessage = result.Error ?? "Resultado não encontrado.";
                    }
                    else
                    {
                        // Backoff exponencial: 1s, 2s, 4s
                        await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)));
                        continue;
                    }
                }
                else if (result.Value == null || result.Value.Count == 0)
                {
                    IsEmpty = true;
                }
                else
                {
                    ApplyScores(result.Value[0]);
                }

                break; // Sucesso ou empty state — sai do loop
            }
            catch (OperationCanceledException)
            {
                HasError     = true;
                ErrorMessage = "Operação cancelada.";
                break;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"[PersonalityResult] Tentativa {attempt}: {ex}");

                if (attempt == MaxRetries)
                {
                    HasError     = true;
                    ErrorMessage = "Sem conexão. Verifique sua internet e tente novamente.";
                }
                else
                {
                    await Task.Delay(TimeSpan.FromSeconds(Math.Pow(2, attempt - 1)));
                }
            }
        }

        IsLoading = false;
    }

    // ════════════════════════════════════════════════════
    // NAVEGAÇÃO
    // ════════════════════════════════════════════════════

    [RelayCommand]
    private async Task NavigateToDailyAdviceAsync()
    {
        // Serializa scores para query parameter (O,C,E,A,N em percentuais)
        var scores = string.Join(",",
            OpennessPercent.ToString("F1"),
            ConscientiousnessPercent.ToString("F1"),
            ExtraversionPercent.ToString("F1"),
            AgreeablenessPercent.ToString("F1"),
            NeuroticismPercent.ToString("F1"));

        await Shell.Current.GoToAsync($"//daily-advice?scores={scores}");
    }

    [RelayCommand]
    private async Task RetakeTestAsync()
        => await Shell.Current.GoToAsync("//personality-test");

    [RelayCommand]
    private async Task GoBackAsync()
        => await Shell.Current.GoToAsync("..");

    // ════════════════════════════════════════════════════
    // COMPARTILHAR
    // ════════════════════════════════════════════════════

    [RelayCommand]
    private async Task ShareResultAsync()
    {
        var text =
            $"🧠 Meu Perfil Big Five — MindPath\n\n" +
            $"{ProfileEmoji} {ProfileTitle}\n\n" +
            $"🟣 Abertura:          {OpennessPercent:F0}%\n" +
            $"🔵 Conscienciosidade: {ConscientiousnessPercent:F0}%\n" +
            $"🟡 Extroversão:       {ExtraversionPercent:F0}%\n" +
            $"🟢 Amabilidade:       {AgreeablenessPercent:F0}%\n" +
            $"🔴 Neuroticismo:      {NeuroticismPercent:F0}%\n\n" +
            "Descubra seu perfil em MindPath 🌱";

        await Share.RequestAsync(new ShareTextRequest
        {
            Text  = text,
            Title = "Meu Perfil de Personalidade"
        });
    }

    // ════════════════════════════════════════════════════
    // PRIVADO — APLICAR SCORES E CALCULAR PERFIL
    // ════════════════════════════════════════════════════

    private void ApplyScores(PersonalityResultSummary summary)
    {
        OpennessPercent          = summary.OpennessScore;
        ConscientiousnessPercent = summary.ConscientiousnessScore;
        ExtraversionPercent      = summary.ExtraversionScore;
        AgreeablenessPercent     = summary.AgreeablenessScore;
        NeuroticismPercent       = summary.NeuroticismScore;

        OnPropertyChanged(nameof(ScoresArray));
        OnPropertyChanged(nameof(OpennessScore));
        OnPropertyChanged(nameof(ConscientiousnessScore));
        OnPropertyChanged(nameof(ExtraversionScore));
        OnPropertyChanged(nameof(AgreeablenessScore));
        OnPropertyChanged(nameof(NeuroticismScore));

        CalculateProfile();
    }

    /// <summary>
    /// Determina o arquétipo de personalidade baseado nos traços dominantes.
    /// Lógica: identifica os 2 traços mais altos (exceto Neuroticismo) e combina-os.
    /// </summary>
    private void CalculateProfile()
    {
        var traits = new[]
        {
            (trait: PersonalityTrait.Openness,          score: OpennessPercent),
            (trait: PersonalityTrait.Conscientiousness, score: ConscientiousnessPercent),
            (trait: PersonalityTrait.Extraversion,      score: ExtraversionPercent),
            (trait: PersonalityTrait.Agreeableness,     score: AgreeablenessPercent),
        };

        var top2 = traits.OrderByDescending(t => t.score).Take(2).ToArray();
        bool highNeuroticism = NeuroticismPercent > 65;

        // Perfil especial para Neuroticismo alto
        if (highNeuroticism)
        {
            ProfileEmoji       = "🌊";
            ProfileTitle       = "Sensível e Profundo";
            ProfileDescription =
                "Você sente o mundo com grande intensidade. Sua sensibilidade é um superpoder quando canalizada — " +
                "traz empatia, criatividade e profundidade às relações. O caminho é aprender a navegar as ondas emocionais " +
                "sem ser levado por elas.";
            return;
        }

        var dominant = top2[0].trait;
        var secondary = top2[1].trait;

        (ProfileEmoji, ProfileTitle, ProfileDescription) = (dominant, secondary) switch
        {
            (PersonalityTrait.Openness, PersonalityTrait.Extraversion) => (
                "🚀", "Explorador Visionário",
                "Sua combinação de curiosidade intelectual e energia social cria um perfil naturalmente inovador. " +
                "Você prospera em ambientes dinâmicos, conecta ideias que outros não veem e inspira pessoas ao redor com entusiasmo genuíno."),

            (PersonalityTrait.Openness, PersonalityTrait.Agreeableness) => (
                "🌿", "Explorador Empático",
                "Curioso e acolhedor, você une abertura à experiência com profunda sensibilidade humana. " +
                "Sua combinação cria conexões autênticas e pensamento criativo que considera o impacto nas pessoas."),

            (PersonalityTrait.Openness, PersonalityTrait.Conscientiousness) => (
                "🔬", "Inovador Disciplinado",
                "Você combina imaginação com execução. Enquanto muitos criativos lutam com foco, você transforma " +
                "grandes ideias em realidade com consistência e rigor. Um perfil raro e poderoso."),

            (PersonalityTrait.Conscientiousness, PersonalityTrait.Agreeableness) => (
                "🏛️", "Pilar Confiável",
                "Organizado, ético e colaborativo — você é o tipo de pessoa em quem todos confiam. " +
                "Sua combinação cria líderes naturais de alta integridade, que entregam resultados sem sacrificar as pessoas."),

            (PersonalityTrait.Conscientiousness, PersonalityTrait.Extraversion) => (
                "⚡", "Líder Executor",
                "Você combina a energia social da liderança com a disciplina de quem executa. " +
                "Ambientes de alta performance são seu habitat natural — você entrega metas e ainda motiva a equipe."),

            (PersonalityTrait.Extraversion, PersonalityTrait.Agreeableness) => (
                "☀️", "Conector Humano",
                "Seu calor natural e energia social criam redes de conexão genuína. " +
                "Você é o elo que une pessoas e ambientes, transformando grupos em comunidades. " +
                "Um dom raro nas relações interpessoais."),

            _ => (
                "🧭", "Perfil Equilibrado",
                "Você apresenta um perfil notavelmente balanceado entre os cinco traços, " +
                "o que traz flexibilidade para adaptar-se a diferentes contextos e relações. " +
                "Seu superpoder é a adaptabilidade.")
        };
    }
}
