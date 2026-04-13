// MindPath.Mobile — IPersonalityRepository.cs
// Pasta: Repositories/

using MindPath.Mobile.Models;

namespace MindPath.Mobile.Repositories;

public interface IPersonalityRepository
{
    Task<Result<IReadOnlyList<PersonalityQuestion>>> GetQuestionsAsync(CancellationToken ct = default);
    Task<Result<TestResultDto>> SubmitTestAsync(TestSubmissionDto submission, CancellationToken ct = default);
    Task<Result<IReadOnlyList<PersonalityResultSummary>>> GetHistoryAsync(int limit = 10, CancellationToken ct = default);
}
