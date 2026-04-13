// MindPath.Mobile — PersonalityRepository.cs
// Camada de dados: Firebase Firestore via Plugin.Firebase.Firestore (SDK mobile para MAUI)
// Padrão: Repository + Result<T> (sem exceções vazando para a UI)
// Multi-tenancy: isolamento por uid — users/{uid}/personalityResults/{resultId}

using MindPath.Mobile.Models;
using Plugin.Firebase.Firestore;
using System.Diagnostics;

namespace MindPath.Mobile.Repositories;

/// <summary>
/// Contrato de acesso a dados para o domínio de Testes de Personalidade.
/// </summary>
public interface IPersonalityRepository
{
    Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(CancellationToken ct = default);
    Task<Result<TestResultDto>> SubmitTestAsync(TestSubmissionDto submission, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PersonalityResultSummary>>> GetHistoryAsync(int limit = 10, CancellationToken ct = default);
}

/// <summary>
/// Acesso assíncrono ao Firestore para o domínio de Testes de Personalidade.
/// Cada usuário tem seus dados completamente isolados (multi-tenancy por uid).
/// </summary>
public sealed class PersonalityRepository : IPersonalityRepository
{
    // ─── Constantes de coleção
    private const string UsersCollection   = "users";
    private const string ResultsCollection = "personalityResults";
    private const string TestsCollection   = "personalityTests";

    private readonly IFirebaseFirestore    _db;
    private readonly IFirebaseAuthService  _auth;

    public PersonalityRepository(IFirebaseFirestore db, IFirebaseAuthService auth)
    {
        _db   = db;
        _auth = auth;
    }

    // ─── Referência isolada por usuário (garante multi-tenancy)
    private ICollectionReference UserResults =>
        _db.GetCollection(UsersCollection)
           .GetDocument(_auth.CurrentUserId
                        ?? throw new UnauthorizedAccessException(
                            "Usuário não autenticado ao acessar Firestore."))
           .GetCollection(ResultsCollection);

    // ══════════════════════════════════════════════════
    // QUESTÕES
    // ══════════════════════════════════════════════════

    public async Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(
        CancellationToken ct = default)
    {
        try
        {
            var snapshot = await _db
                .GetCollection(TestsCollection)
                .GetDocument("bigFive")
                .GetCollection("questions")
                .OrderedBy("order")
                .GetDocumentsAsync();

            var docs = snapshot.Documents.ToList();
            if (docs.Count == 0)
                return Result<IReadOnlyList<PersonalityQuestion>>.Failure(
                    "Nenhuma questão encontrada.");

            var questions = docs
                .Select(doc =>
                {
                    var data = doc.Data;
                    return new PersonalityQuestion(
                        Id:    Convert.ToInt32(data["id"]),
                        Text:  (string)data["text"],
                        Trait: Enum.Parse<PersonalityTrait>((string)data["trait"]));
                })
                .ToList()
                .AsReadOnly();

            return Result<IReadOnlyList<PersonalityQuestion>>.Success(questions);
        }
        catch (OperationCanceledException)
        {
            return Result<IReadOnlyList<PersonalityQuestion>>.Failure("Operação cancelada.");
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PersonalityRepository] GetQuestions: {ex}");
            return Result<IReadOnlyList<PersonalityQuestion>>.Failure("Erro ao carregar questões.");
        }
    }

    // ══════════════════════════════════════════════════
    // SUBMISSÃO E CÁLCULO DO BIG FIVE
    // ══════════════════════════════════════════════════

    public async Task<Result<TestResultDto>> SubmitTestAsync(
        TestSubmissionDto submission,
        CancellationToken ct = default)
    {
        try
        {
            var scores   = CalculateBigFiveScores(submission.Answers);
            var resultId = Guid.NewGuid().ToString("N");

            var doc = new Dictionary<string, object>
            {
                { "resultId",          resultId                  },
                { "userId",            _auth.CurrentUserId!      },
                { "createdAt",         DateTime.UtcNow.ToString("O") },
                { "version",           "1.0"                     },
                { "openness",          scores.Openness           },
                { "conscientiousness", scores.Conscientiousness  },
                { "extraversion",      scores.Extraversion       },
                { "agreeableness",     scores.Agreeableness      },
                { "neuroticism",       scores.Neuroticism        },
                { "rawAnswers",        submission.Answers.Select(a => new Dictionary<string, object>
                    {
                        { "questionId", a.QuestionId },
                        { "score",      a.Score      }
                    }).ToList()
                }
            };

            await UserResults.GetDocument(resultId).SetDataAsync(doc);

            return Result<TestResultDto>.Success(new TestResultDto(resultId));
        }
        catch (UnauthorizedAccessException)
        {
            throw;
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PersonalityRepository] Submit: {ex}");
            return Result<TestResultDto>.Failure("Falha ao salvar resultado.");
        }
    }

    public async Task<Result<IReadOnlyList<PersonalityResultSummary>>> GetHistoryAsync(
        int limit = 10,
        CancellationToken ct = default)
    {
        try
        {
            var snapshot = await UserResults
                .OrderedBy("createdAt", descending: true)
                .LimitedTo(limit)
                .GetDocumentsAsync();

            var results = snapshot.Documents
                .Select(doc =>
                {
                    var data = doc.Data;
                    return new PersonalityResultSummary(
                        ResultId:               (string)data["resultId"],
                        CreatedAt:              DateTime.Parse((string)data["createdAt"]),
                        OpennessScore:          Convert.ToDouble(data["openness"]),
                        ConscientiousnessScore: Convert.ToDouble(data["conscientiousness"]),
                        ExtraversionScore:      Convert.ToDouble(data["extraversion"]),
                        AgreeablenessScore:     Convert.ToDouble(data["agreeableness"]),
                        NeuroticismScore:       Convert.ToDouble(data["neuroticism"]));
                })
                .ToList()
                .AsReadOnly();

            return Result<IReadOnlyList<PersonalityResultSummary>>.Success(results);
        }
        catch (Exception ex)
        {
            Debug.WriteLine($"[PersonalityRepository] GetHistory: {ex}");
            return Result<IReadOnlyList<PersonalityResultSummary>>.Failure("Erro ao buscar histórico.");
        }
    }

    // ══════════════════════════════════════════════════
    // CÁLCULO BIG FIVE
    // ══════════════════════════════════════════════════

    private static BigFiveScores CalculateBigFiveScores(IEnumerable<AnswerDto> answers)
    {
        var byTrait = answers
            .GroupBy(a => a.TraitId)
            .ToDictionary(g => g.Key, g => g.Average(a => a.Score));

        static double Normalize(double avg) => Math.Round((avg - 1) / 4.0 * 100, 1);

        return new BigFiveScores(
            Openness:          Normalize(byTrait.GetValueOrDefault("O", 3.0)),
            Conscientiousness: Normalize(byTrait.GetValueOrDefault("C", 3.0)),
            Extraversion:      Normalize(byTrait.GetValueOrDefault("E", 3.0)),
            Agreeableness:     Normalize(byTrait.GetValueOrDefault("A", 3.0)),
            Neuroticism:       Normalize(byTrait.GetValueOrDefault("N", 3.0)));
    }

    private record BigFiveScores(
        double Openness,
        double Conscientiousness,
        double Extraversion,
        double Agreeableness,
        double Neuroticism);
}

// ──────────────────────────────────────────────────────────
// FirebaseAuthService — wrapper sobre Firebase Auth SDK
// ──────────────────────────────────────────────────────────

public interface IFirebaseAuthService
{
    string? CurrentUserId  { get; }
    string? CurrentUserEmail { get; }
    bool    IsAuthenticated  { get; }

    Task<Result<FirebaseUserDto>> SignInWithEmailAsync(string email, string password, CancellationToken ct = default);
    Task<Result<FirebaseUserDto>> SignInWithGoogleAsync(CancellationToken ct = default);
    Task<Result<FirebaseUserDto>> CreateAccountAsync(string email, string password, string displayName, CancellationToken ct = default);
    Task SignOutAsync();
    Task<string?> GetIdTokenAsync(bool forceRefresh = false);
}

public sealed class FirebaseAuthService : IFirebaseAuthService
{
    private readonly Plugin.Firebase.Auth.IFirebaseAuth _firebaseAuth;

    public FirebaseAuthService(Plugin.Firebase.Auth.IFirebaseAuth firebaseAuth)
        => _firebaseAuth = firebaseAuth;

    public string? CurrentUserId    => _firebaseAuth.CurrentUser?.Uid;
    public string? CurrentUserEmail => _firebaseAuth.CurrentUser?.Email;
    public bool    IsAuthenticated  => _firebaseAuth.CurrentUser != null;

    public async Task<Result<FirebaseUserDto>> SignInWithEmailAsync(
        string email, string password, CancellationToken ct = default)
    {
        try
        {
            var result = await _firebaseAuth.SignInWithEmailAndPasswordAsync(email, password);
            return Result<FirebaseUserDto>.Success(
                new FirebaseUserDto(result.User.Uid, result.User.Email, result.User.DisplayName));
        }
        catch (Exception ex)
        {
            return Result<FirebaseUserDto>.Failure(MapFirebaseError(ex));
        }
    }

    public async Task<Result<FirebaseUserDto>> CreateAccountAsync(
        string email, string password, string displayName, CancellationToken ct = default)
    {
        try
        {
            var result = await _firebaseAuth.CreateUserWithEmailAndPasswordAsync(email, password);
            await result.User.UpdateProfileAsync(displayName);
            await result.User.SendEmailVerificationAsync();
            return Result<FirebaseUserDto>.Success(
                new FirebaseUserDto(result.User.Uid, email, displayName));
        }
        catch (Exception ex)
        {
            return Result<FirebaseUserDto>.Failure(MapFirebaseError(ex));
        }
    }

    public async Task<string?> GetIdTokenAsync(bool forceRefresh = false)
        => await _firebaseAuth.CurrentUser?.GetIdTokenAsync(forceRefresh)!;

    public async Task SignOutAsync() => await _firebaseAuth.SignOutAsync();

    // Google Sign-In requer implementação nativa por plataforma (Android/iOS)
    public Task<Result<FirebaseUserDto>> SignInWithGoogleAsync(CancellationToken ct = default)
        => throw new NotImplementedException("Implementar via Google Sign-In SDK por plataforma.");

    private static string MapFirebaseError(Exception ex) => ex.Message switch
    {
        var m when m.Contains("wrong-password")    => "Senha incorreta.",
        var m when m.Contains("user-not-found")    => "Conta não encontrada.",
        var m when m.Contains("email-already-in")  => "E-mail já está em uso.",
        var m when m.Contains("weak-password")     => "Senha muito fraca (mínimo 8 caracteres).",
        var m when m.Contains("invalid-email")     => "E-mail inválido.",
        var m when m.Contains("too-many-requests") => "Muitas tentativas. Tente novamente em breve.",
        _                                          => "Erro de autenticação. Tente novamente."
    };
}

// ─── DTOs e types complementares
public record FirebaseUserDto(string Uid, string? Email, string? DisplayName);

public record PersonalityResultSummary(
    string   ResultId,
    DateTime CreatedAt,
    double   OpennessScore,
    double   ConscientiousnessScore,
    double   ExtraversionScore,
    double   AgreeablenessScore,
    double   NeuroticismScore);

// ─── Result<T>: pattern de erro sem exceção
public sealed class Result<T>
{
    public bool    IsSuccess { get; private init; }
    public T?      Value     { get; private init; }
    public string? Error     { get; private init; }

    public static Result<T> Success(T value)      => new() { IsSuccess = true,  Value = value };
    public static Result<T> Failure(string error) => new() { IsSuccess = false, Error = error };
}
