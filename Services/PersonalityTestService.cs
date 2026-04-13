// MindPath.Mobile — PersonalityTestService.cs
// Camada de serviço: implementa IPersonalityTestService delegando ao IPersonalityRepository
// O ViewModel só conhece IPersonalityTestService — o repositório Firestore fica isolado

using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.Services;

/// <summary>
/// Contrato de operações do Teste de Personalidade para o ViewModel.
/// </summary>
public interface IPersonalityTestService
{
    Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(CancellationToken ct = default);
    Task<Result<TestResultDto>> SubmitTestAsync(TestSubmissionDto submission, CancellationToken ct = default);
}

/// <summary>
/// Implementação que delega ao repositório Firestore.
/// Aqui podem ser adicionadas regras de negócio (cache, validações extras, etc.).
/// </summary>
public sealed class PersonalityTestService : IPersonalityTestService
{
    private readonly IPersonalityRepository _repository;

    public PersonalityTestService(IPersonalityRepository repository)
        => _repository = repository;

    public Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(CancellationToken ct = default)
        => _repository.GetQuestionsAsync(ct);

    public Task<Result<TestResultDto>> SubmitTestAsync(TestSubmissionDto submission, CancellationToken ct = default)
        => _repository.SubmitTestAsync(submission, ct);
}
