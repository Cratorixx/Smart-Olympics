using SmartOlympics.Models;

namespace SmartOlympics.Services;

public record AiJudgeEvaluation(
    int UnnecessaryComplexity,
    int ArchitecturalAbsurdity,
    int ActuallyWorks,
    int SatiricalPresentation,
    double WeightedScore,
    bool RecommendFlagTooSimple,
    int ConfidencePercent,
    string VerdictLabel,
    string Critique,
    string ModelInfo
);

public interface IAiJudgeService
{
    Task<AiJudgeEvaluation> EvaluateSubmissionAsync(SubmissionItem submission);
}
