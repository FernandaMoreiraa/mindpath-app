// MindPath.Mobile — Models.cs
// Pasta: Models/
// Todos os modelos compartilhados entre ViewModels e Repositories

namespace MindPath.Mobile.Models;

// ─── Questão do teste
public record PersonalityQuestion(int Id, string Text, PersonalityTrait Trait);

// ─── Opção da escala Likert
public record LikertOption(int Score, string Label);

// ─── Traços OCEAN
public enum PersonalityTrait
{
    Openness,           // O — Abertura à experiência
    Conscientiousness,  // C — Conscienciosidade
    Extraversion,       // E — Extroversão
    Agreeableness,      // A — Amabilidade
    Neuroticism         // N — Neuroticismo
}

// ─── DTO de submissão (enviado para o Firestore)
public class TestSubmissionDto
{
    public List<AnswerDto> Answers { get; set; } = [];
}

// ─── DTO de resposta individual — TraitId adicionado (corrige bug #1)
public record AnswerDto
{
    public int    QuestionId { get; init; }
    public int    Score      { get; init; }
    public string TraitId    { get; init; } = string.Empty; // "O","C","E","A","N"
}

// ─── DTO de resultado retornado após submissão
public record TestResultDto(string ResultId);

// ─── Resumo de resultado para histórico
public record PersonalityResultSummary(
    string   ResultId,
    DateTime CreatedAt,
    double   OpennessScore,
    double   ConscientiousnessScore,
    double   ExtraversionScore,
    double   AgreeablenessScore,
    double   NeuroticismScore);

// ─── Result<T>: padrão de retorno sem exceções vazando para a UI
public sealed class Result<T>
{
    public bool    IsSuccess { get; private init; }
    public T?      Value     { get; private init; }
    public string? Error     { get; private init; }

    public static Result<T> Success(T value)
        => new() { IsSuccess = true,  Value = value };

    public static Result<T> Failure(string error)
        => new() { IsSuccess = false, Error = error };
}
