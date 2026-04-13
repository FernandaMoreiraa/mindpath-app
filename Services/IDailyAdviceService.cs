// MindPath.Mobile — IDailyAdviceService.cs
// Interface do serviço de conselhos diários personalizados

using MindPath.Mobile.Models;
using MindPath.Mobile.Repositories;

namespace MindPath.Mobile.Services;

/// <summary>
/// Gera conselhos diários personalizados com base no perfil OCEAN do usuário.
/// O algoritmo prioriza: Neuroticismo alto > traço com menor score.
/// </summary>
public interface IDailyAdviceService
{
    /// <summary>
    /// Retorna o conselho de hoje baseado nos scores do usuário.
    /// A rotação é determinada pelo dia do ano (modulo número de mensagens por traço),
    /// garantindo que o usuário veja uma mensagem diferente a cada dia.
    /// </summary>
    DailyAdvice GetTodayAdvice(PersonalityResultSummary scores);

    /// <summary>
    /// Retorna uma lista de conselhos para um traço específico.
    /// Útil para preview e histórico.
    /// </summary>
    IReadOnlyList<DailyAdvice> GetAdviceForTrait(PersonalityTrait trait, int count = 5);

    /// <summary>
    /// Determina qual traço deve ser o foco do dia baseado nos scores.
    /// </summary>
    PersonalityTrait GetFocusTrait(PersonalityResultSummary scores);
}
