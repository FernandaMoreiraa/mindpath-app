// MindPath.Mobile — PersonalityTestViewModel.cs
// Padrão: MVVM com CommunityToolkit.Mvvm
// Testa: Big Five (OCEAN) — Abertura, Conscienciosidade, Extroversão, Amabilidade, Neuroticismo

using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using MindPath.Mobile.Models;
using MindPath.Mobile.Services;

// Modelos agora em MindPath.Mobile.Models (Models.cs)

namespace MindPath.Mobile.ViewModels;

/// <summary>
/// ViewModel do fluxo de Teste de Personalidade (Big Five).
/// Gerencia navegação entre questões, validação, e submissão segura ao backend.
/// </summary>
[QueryProperty(nameof(ReturnRoute), "returnRoute")]
public partial class PersonalityTestViewModel : ObservableObject
{
    // ─── Dependências injetadas (DI via MauiProgram.cs)
    private readonly IPersonalityTestService _testService;
    private readonly IConnectivity _connectivity;
    private readonly IAlertService _alertService;

    public PersonalityTestViewModel(
        IPersonalityTestService testService,
        IConnectivity connectivity,
        IAlertService alertService)
    {
        _testService  = testService;
        _connectivity = connectivity;
        _alertService = alertService;
    }

    // ─── Propriedades observáveis (source generator do CommunityToolkit)

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(ProgressPercentage))]
    [NotifyPropertyChangedFor(nameof(ProgressText))]
    [NotifyCanExecuteChangedFor(nameof(NextQuestionCommand))]
    [NotifyCanExecuteChangedFor(nameof(PreviousQuestionCommand))]
    private int _currentQuestionIndex = 0;

    [ObservableProperty]
    [NotifyPropertyChangedFor(nameof(IsLastQuestion))]
    [NotifyCanExecuteChangedFor(nameof(SubmitTestCommand))]
    private ObservableCollection<PersonalityQuestion> _questions = [];

    [ObservableProperty]
    [NotifyCanExecuteChangedFor(nameof(NextQuestionCommand))]
    [NotifyCanExecuteChangedFor(nameof(SubmitTestCommand))]
    private int? _selectedAnswerScore = null;

    [ObservableProperty]
    private bool _isLoading = false;

    [ObservableProperty]
    private bool _hasError = false;

    [ObservableProperty]
    private string _errorMessage = string.Empty;

    [ObservableProperty]
    private string _returnRoute = string.Empty;

    // Dicionário de respostas: QuestionId -> Score (1-5)
    private readonly Dictionary<int, int> _answers = [];

    // ─── Propriedades calculadas (sem [ObservableProperty] — computadas)

    public PersonalityQuestion? CurrentQuestion =>
        Questions.Count > 0 && CurrentQuestionIndex < Questions.Count
            ? Questions[CurrentQuestionIndex]
            : null;

    public double ProgressPercentage =>
        Questions.Count == 0 ? 0 : (double)(CurrentQuestionIndex + 1) / Questions.Count;

    public string ProgressText =>
        Questions.Count == 0 ? "" : $"Pergunta {CurrentQuestionIndex + 1} de {Questions.Count}";

    public bool IsLastQuestion =>
        Questions.Count > 0 && CurrentQuestionIndex == Questions.Count - 1;

    public bool IsFirstQuestion => CurrentQuestionIndex == 0;

    // Opções de resposta na escala Likert (1-5)
    // Uses SelectableLikertOption (ObservableObject) so IsSelected can be bound
    // directly in XAML — avoids the broken ConverterParameter={Binding ...} pattern.
    public ObservableCollection<SelectableLikertOption> LikertOptions { get; } =
    [
        new() { Score = 1, Label = "Discordo totalmente" },
        new() { Score = 2, Label = "Discordo"            },
        new() { Score = 3, Label = "Neutro"              },
        new() { Score = 4, Label = "Concordo"            },
        new() { Score = 5, Label = "Concordo totalmente" },
    ];

    // Called automatically by CommunityToolkit source generator when SelectedAnswerScore changes.
    partial void OnSelectedAnswerScoreChanged(int? value)
    {
        foreach (var opt in LikertOptions)
            opt.IsSelected = opt.Score == value;
    }

    // ─── INICIALIZAÇÃO

    /// <summary>
    /// Carrega as questões do backend. Chamado pelo OnNavigatedTo da View.
    /// </summary>
    [RelayCommand]
    public async Task InitializeAsync()
    {
        if (_connectivity.NetworkAccess != NetworkAccess.Internet)
        {
            await _alertService.ShowAlertAsync(
                "Sem conexão",
                "Verifique sua internet e tente novamente.");
            return;
        }

        IsLoading  = true;
        HasError   = false;
        ErrorMessage = string.Empty;

        try
        {
            var result = await _testService.GetQuestionsAsync();

            if (!result.IsSuccess || result.Value == null)
            {
                HasError     = true;
                ErrorMessage = result.Error ?? "Erro ao carregar o teste.";
                return;
            }

            Questions              = new ObservableCollection<PersonalityQuestion>(result.Value);
            CurrentQuestionIndex   = 0;
            SelectedAnswerScore    = null;
            _answers.Clear();

            // Restaurar resposta anterior se o usuário voltar para esta pergunta
            RestoreCurrentAnswer();
        }
        catch (OperationCanceledException)
        {
            // Ignorar — usuário navegou para fora
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = "Ocorreu um erro inesperado. Tente novamente.";

            // Log técnico — não expor stack trace ao usuário
            System.Diagnostics.Debug.WriteLine($"[PersonalityTest] Erro ao carregar: {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    // ─── NAVEGAÇÃO ENTRE QUESTÕES

    [RelayCommand(CanExecute = nameof(CanGoNext))]
    private void NextQuestion()
    {
        // Salvar resposta atual antes de avançar
        SaveCurrentAnswer();

        CurrentQuestionIndex++;

        // Restaurar resposta já dada para esta pergunta (se houver)
        RestoreCurrentAnswer();

        // Notificar propriedades que dependem do índice
        OnPropertyChanged(nameof(CurrentQuestion));
        OnPropertyChanged(nameof(IsFirstQuestion));
    }

    private bool CanGoNext() =>
        SelectedAnswerScore.HasValue && !IsLastQuestion && !IsLoading;

    [RelayCommand(CanExecute = nameof(CanGoPrevious))]
    private void PreviousQuestion()
    {
        SaveCurrentAnswer();
        CurrentQuestionIndex--;
        RestoreCurrentAnswer();

        OnPropertyChanged(nameof(CurrentQuestion));
        OnPropertyChanged(nameof(IsFirstQuestion));
    }

    private bool CanGoPrevious() =>
        !IsFirstQuestion && !IsLoading;

    /// <summary>
    /// Chamado quando o usuário toca em uma opção Likert.
    /// </summary>
    [RelayCommand]
    private void SelectAnswer(int score)
    {
        // Validação: score deve estar entre 1 e 5
        if (score < 1 || score > 5) return;

        SelectedAnswerScore = score;

        // UX: avança automaticamente após 350ms (experiência de quiz fluida)
        if (!IsLastQuestion)
        {
            MainThread.BeginInvokeOnMainThread(async () =>
            {
                await Task.Delay(350);
                if (SelectedAnswerScore == score) // Garantir que não mudou
                    NextQuestionCommand.Execute(null);
            });
        }
    }

    // ─── SUBMISSÃO FINAL

    [RelayCommand(CanExecute = nameof(CanSubmit))]
    private async Task SubmitTestAsync()
    {
        // Salvar última resposta
        SaveCurrentAnswer();

        // Validação final: todas as questões respondidas?
        if (_answers.Count < Questions.Count)
        {
            var unanswered = Questions.Count - _answers.Count;
            await _alertService.ShowAlertAsync(
                "Teste incompleto",
                $"Você ainda tem {unanswered} pergunta(s) sem resposta.");
            return;
        }

        if (_connectivity.NetworkAccess != NetworkAccess.Internet)
        {
            await _alertService.ShowAlertAsync(
                "Sem conexão",
                "Conecte-se à internet para enviar o teste.");
            return;
        }

        IsLoading = true;

        try
        {
            // Construir DTO para envio — NUNCA enviar dados brutos sem validação
            var submission = new TestSubmissionDto
            {
                // QuestionId não deve ser manipulável pelo cliente.
                // O backend valida se os IDs pertencem ao teste em andamento.
                Answers = _answers
                    .Select(kv => new AnswerDto
                    {
                        QuestionId = kv.Key,
                        Score      = kv.Value,
                        TraitId    = TraitToId(Questions.FirstOrDefault(q => q.Id == kv.Key)?.Trait ?? PersonalityTrait.Openness)
                    })
                    .ToList()
            };

            var result = await _testService.SubmitTestAsync(submission);

            if (!result.IsSuccess)
            {
                HasError     = true;
                ErrorMessage = result.Error ?? "Falha ao enviar o teste.";
                return;
            }

            // Navegar para a tela de resultados
            await Shell.Current.GoToAsync(
                $"//personality-result?resultId={result.Value!.ResultId}");
        }
        catch (UnauthorizedAccessException)
        {
            // Token expirado — AuthService deve fazer refresh automático
            // Se falhar, redireciona para login
            await Shell.Current.GoToAsync("//login");
        }
        catch (Exception ex)
        {
            HasError     = true;
            ErrorMessage = "Erro ao enviar. Tente novamente.";
            System.Diagnostics.Debug.WriteLine($"[PersonalityTest] Erro no submit: {ex}");
        }
        finally
        {
            IsLoading = false;
        }
    }

    private bool CanSubmit() =>
        IsLastQuestion && SelectedAnswerScore.HasValue && !IsLoading;

    // ─── MÉTODOS AUXILIARES (privados)

    private static string TraitToId(PersonalityTrait trait) => trait switch
    {
        PersonalityTrait.Conscientiousness => "C",
        PersonalityTrait.Extraversion      => "E",
        PersonalityTrait.Agreeableness     => "A",
        PersonalityTrait.Neuroticism       => "N",
        _                                  => "O"
    };

    private void SaveCurrentAnswer()
    {
        if (CurrentQuestion != null && SelectedAnswerScore.HasValue)
            _answers[CurrentQuestion.Id] = SelectedAnswerScore.Value;
    }

    private void RestoreCurrentAnswer()
    {
        SelectedAnswerScore = CurrentQuestion != null
            && _answers.TryGetValue(CurrentQuestion.Id, out var score)
                ? score
                : null;
    }
}

// Modelos movidos para Models.cs (namespace MindPath.Mobile.Models)
