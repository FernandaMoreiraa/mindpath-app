// MindPath.Mobile — Models.cs
// Modelos compartilhados entre ViewModels, Serviços e Repositórios

namespace MindPath.Mobile.Models;

// ─── Domínio de Teste de Personalidade

public record PersonalityQuestion(int Id, string Text, PersonalityTrait Trait);

public enum PersonalityTrait
{
    Openness,           // Abertura à experiência
    Conscientiousness,  // Conscienciosidade
    Extraversion,       // Extroversão
    Agreeableness,      // Amabilidade
    Neuroticism         // Neuroticismo
}

// ─── DTOs de submissão

public class TestSubmissionDto
{
    public List<AnswerDto> Answers { get; set; } = [];
}

public record AnswerDto
{
    public int    QuestionId { get; init; }
    public int    Score      { get; init; }
    public string TraitId    { get; init; } = string.Empty;
}

public record TestResultDto(string ResultId);

// ─── Opções Likert (usada na View)
public record LikertOption(int Score, string Label);

/// <summary>
/// Likert option with observable IsSelected state, managed by the ViewModel.
/// Replaces LikertOption in PersonalityTestViewModel so DataTriggers can bind
/// directly to IsSelected instead of requiring a bound ConverterParameter
/// (ConverterParameter is NOT a BindableProperty in MAUI — bindings on it are silently ignored).
/// </summary>
public partial class SelectableLikertOption : CommunityToolkit.Mvvm.ComponentModel.ObservableObject
{
    public int    Score { get; init; }
    public string Label { get; init; } = string.Empty;

    [CommunityToolkit.Mvvm.ComponentModel.ObservableProperty]
    private bool _isSelected;
}

// ─── Jornada de Evolução Diária

/// <summary>
/// Representa um conselho/desafio diário personalizado com base no perfil OCEAN do usuário.
/// </summary>
public record DailyAdvice(
    string          Title,        // Ex: "Explore o desconhecido"
    string          Subtitle,     // Ex: "Desafio de Abertura · Nível Fácil"
    string          Description,  // Texto psicológico (2-3 frases)
    string          Challenge,    // Ação concreta para hoje
    string          Category,     // "Micro-desafio" | "Mindfulness" | "TCC" | "CNV" | "Autoestima"
    string          CategoryIcon, // Ícone emoji para a categoria
    PersonalityTrait FocusTrait,  // Traço que está sendo trabalhado
    int             Difficulty    // 1=Fácil, 2=Médio, 3=Desafiador
);

/// <summary>
/// Nível de dificuldade legível para exibição.
/// </summary>
public static class DifficultyLabel
{
    public static string From(int level) => level switch
    {
        1 => "Fácil",
        2 => "Médio",
        3 => "Desafiador",
        _ => "Fácil"
    };
}
