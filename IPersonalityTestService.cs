// MindPath.Mobile — IPersonalityTestService.cs
// Pasta: Services/
// Ponte entre o ViewModel e o Repository — isola a UI da camada de dados

using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.Services;

// ─── Interface (o ViewModel só conhece isso)
public interface IPersonalityTestService
{
    Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(CancellationToken ct = default);
    Task<Result<TestResultDto>> SubmitTestAsync(TestSubmissionDto submission, CancellationToken ct = default);
}

// ─── Implementação concreta (delega ao Repository)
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
