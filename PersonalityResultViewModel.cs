// MindPath.Mobile — PersonalityResultViewModel.cs
// Pasta: ViewModels/
// Carrega o resultado do Firestore e expõe os scores para a View

using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.ViewModels;

[QueryProperty(nameof(ResultId), "resultId")]
public partial class PersonalityResultViewModel : ObservableObject
{
    private readonly IPersonalityRepository _repository;
    private readonly IAlertService          _alertService;

    public PersonalityResultViewModel(IPersonalityRepository repository, IAlertService alertService)
    {
        _repository   = repository;
        _alertService = alertService;
    }

    // ─── Query param vindo da navegação Shell
    [ObservableProperty] private string _resultId = string.Empty;

    // ─── Estado
    [ObservableProperty] private bool   _isLoading  = false;
    [ObservableProperty] private bool   _hasError   = false;
    [ObservableProperty] private string _errorMessage = string.Empty;

    // ─── Scores OCEAN (0-100)
    [ObservableProperty] private double _opennessScore          = 0;
    [ObservableProperty] private double _conscientiousnessScore = 0;
    [ObservableProperty] private double _extraversionScore      = 0;
    [ObservableProperty] private double _agreeablenessScore     = 0;
    [ObservableProperty] private double _neuroticismScore       = 0;

    // ─── Perfil calculado
    [ObservableProperty] private string _profileTitle       = string.Empty;
    [ObservableProperty] private string _profileDescription = string.Empty;

    // Scores normalizados 0-1 para o Spider Chart
    public float[] NormalizedScores =>
    [
        (float)(OpennessScore          / 100),
        (float)(ConscientiousnessScore / 100),
        (float)(ExtraversionScore      / 100),
        (float)(AgreeablenessScore     / 100),
        (float)(NeuroticismScore       / 100),
    ];

    // ─── Carrega resultado ao navegar para a tela
    [RelayCommand]
    public async Task InitializeAsync()
    {
        IsLoading = true;
        HasError  = false;

        try
        {
            var history = await _repository.GetHistoryAsync(limit: 1);

            if (!history.IsSuccess || history.Value == null || !history.Value.Any())
            {
                HasError     = true;
                ErrorMessage = "Resultado não encontrado.";
                return;
            }

            var result = history.Value.First();

            OpennessScore          = result.OpennessScore;
            ConscientiousnessScore = result.ConscientiousnessScore;
            ExtraversionScore      = result.ExtraversionScore;
            AgreeablenessScore     = result.AgreeablenessScore;
            NeuroticismScore       = result.NeuroticismScore;

            // Calcular perfil textual
            (ProfileTitle, ProfileDescription) = CalculateProfile();
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = "Erro ao carregar resultado.";
            System.Diagnostics.Debug.WriteLine($"[ResultVM] {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    [RelayCommand]
    private async Task ShareResultAsync()
    {
        await Share.Default.RequestAsync(new ShareTextRequest
        {
            Title = "Meu perfil de personalidade — MindPath",
            Text  = $"Fiz o teste Big Five no MindPath!\n\n" +
                    $"Abertura: {OpennessScore:0}%\n" +
                    $"Conscienciosidade: {ConscientiousnessScore:0}%\n" +
                    $"Extroversão: {ExtraversionScore:0}%\n" +
                    $"Amabilidade: {AgreeablenessScore:0}%\n" +
                    $"Neuroticismo: {NeuroticismScore:0}%\n\n" +
                    $"Perfil: {ProfileTitle}"
        });
    }

    [RelayCommand]
    private async Task RetakeTestAsync()
    {
        var confirm = await _alertService.ShowConfirmAsync(
            "Refazer teste",
            "Deseja fazer o teste novamente? O resultado anterior será mantido no histórico.");

        if (confirm)
            await Shell.Current.GoToAsync("//personality-test");
    }

    // ─── Lógica de perfil baseada nos scores dominantes
    private (string title, string description) CalculateProfile()
    {
        var dominant = new[]
        {
            ("Abertura",         OpennessScore),
            ("Amabilidade",      AgreeablenessScore),
            ("Conscienciosidade",ConscientiousnessScore),
            ("Extroversão",      ExtraversionScore),
        }
        .OrderByDescending(t => t.Item2)
        .Take(2)
        .Select(t => t.Item1)
        .ToList();

        return (dominant[0], dominant[1]) switch
        {
            ("Abertura",    "Amabilidade")       => ("Explorador Empático",    "Você combina criatividade com forte empatia — perfil de quem constrói produtos que as pessoas amam."),
            ("Abertura",    "Conscienciosidade")  => ("Inovador Disciplinado",  "Alta criatividade com organização — o perfil ideal para arquitetar sistemas complexos."),
            ("Amabilidade", "Abertura")           => ("Conector Criativo",      "Você prioriza relações e traz perspectivas únicas para cada interação."),
            ("Amabilidade", "Conscienciosidade")  => ("Colaborador Confiável",  "Empático e organizado — as pessoas sabem que podem contar com você."),
            ("Conscienciosidade", "Abertura")     => ("Construtor Metódico",    "Você transforma ideias criativas em entregas sólidas e bem estruturadas."),
            ("Extroversão", "Amabilidade")        => ("Líder Natural",          "Energético e empático — você inspira equipes e facilita conexões."),
            _ => ("Perfil Equilibrado", "Você apresenta uma combinação balanceada dos traços de personalidade.")
        };
    }
}
