using Microsoft.ML;
using Microsoft.ML.Data;
using Microsoft.ML.Trainers;
using SmartOlympics.Models;

namespace SmartOlympics.Services;

public sealed class MlNetAiJudgeService : IAiJudgeService
{
    private static readonly string[] SimpleKeywords =
    {
        "modulo", "% 2", "n % 2", "console.writeline", "1 line", "one line",
        "plain html", "simple", "minimal", "clean code", "settimeout", "task.delay",
        "no docker", "zero yaml", "localstorage", "input type='checkbox'", "just use"
    };

    private static readonly string[] EnterpriseKeywords =
    {
        "kubernetes", "k8s", "kafka", "grpc", "graphql", "terraform", "helm",
        "istio", "envoy", "redis", "microservice", "docker", "blockchain",
        "pytorch", "tensorflow", "prometheus", "grafana", "mqtt", "rust", "wasm", "webassembly"
    };

    private readonly object _predictLock = new();
    private readonly Lazy<TrainedModels?> _models;

    public MlNetAiJudgeService()
    {
        _models = new Lazy<TrainedModels?>(TryTrainModels, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public Task<AiJudgeEvaluation> EvaluateSubmissionAsync(SubmissionItem submission)
    {
        // Offload ML.NET training/inference off the Blazor UI synchronization context
        // so Render's 0.1 CPU Free tier never freezes or drops the SignalR circuit.
        return Task.Run(() => EvaluateCore(submission));
    }

    private AiJudgeEvaluation EvaluateCore(SubmissionItem submission)
    {
        var input = BuildRow(submission);
        var models = _models.Value;

        int complexity;
        int absurdity;
        int works;
        int presentation;
        bool flagTooSimple;
        float tooSimpleProb;
        string modelInfo;

        if (models is not null)
        {
            lock (_predictLock)
            {
                complexity = ClampScore(models.ComplexityEngine.Predict(input).Score);
                absurdity = ClampScore(models.AbsurdityEngine.Predict(input).Score);
                works = ClampScore(models.WorksEngine.Predict(input).Score);
                presentation = ClampScore(models.PresentationEngine.Predict(input).Score);

                var classPred = models.TooSimpleEngine.Predict(input);
                tooSimpleProb = Math.Clamp(classPred.Probability, 0.01f, 0.99f);
                flagTooSimple = classPred.PredictedLabel || tooSimpleProb >= 0.55f;
            }
            modelInfo = $"ML.NET SDCA Multi-Model ({models.SampleCount} training entries)";
        }
        else
        {
            // Safe fallback if native ML runtime is unavailable in a constrained container
            var isSimple = input.SimpleKeywordHits >= 1 && input.TechStackCount <= 2;
            complexity = isSimple ? 22 : Math.Clamp(62 + (int)input.TechStackCount * 5 + (int)input.EnterpriseKeywordHits * 3, 20, 98);
            absurdity = isSimple ? 20 : Math.Clamp(60 + (int)input.EnterpriseKeywordHits * 4 + (int)(input.LogCloudBill * 5), 20, 98);
            works = isSimple ? 94 : 86;
            presentation = isSimple ? 24 : Math.Clamp(72 + (int)Math.Min(24, input.JustificationWordCount), 20, 96);
            flagTooSimple = isSimple;
            tooSimpleProb = isSimple ? 0.91f : 0.12f;
            modelInfo = "Lightweight Scoring Engine (Fallback Mode)";
        }

        // Guardrail: obvious banned simplicity with tiny stack & low cloud bill
        if (input.SimpleKeywordHits >= 1 && input.TechStackCount <= 2 && submission.EstimatedMonthlyCloudBill < 50)
        {
            flagTooSimple = true;
            tooSimpleProb = Math.Max(tooSimpleProb, 0.89f);
            complexity = Math.Min(complexity, 28);
            absurdity = Math.Min(absurdity, 32);
        }

        var scoreInput = new PeerScoreInput
        {
            UnnecessaryComplexity = complexity,
            ArchitecturalAbsurdity = absurdity,
            ActuallyWorks = works,
            SatiricalPresentation = presentation
        };

        var weighted = scoreInput.WeightedScore;
        var confidence = (int)Math.Round((flagTooSimple ? tooSimpleProb : 1f - tooSimpleProb) * 100f);
        confidence = Math.Clamp(confidence, 55, 99);

        string verdictLabel = flagTooSimple
            ? "FLAG: TOO SIMPLE — HALL OF SHAME RECOMMENDED"
            : weighted switch
            {
                >= 90 => "OVERKILL APPROVED — GOLD MEDAL CONTENDER",
                >= 80 => "OVERKILL APPROVED — SILVER MEDAL CONTENDER",
                _ => "OVERKILL APPROVED — BRONZE MEDAL CONTENDER"
            };

        string critique = BuildCritique(submission, weighted, flagTooSimple);

        return new AiJudgeEvaluation(
            UnnecessaryComplexity: complexity,
            ArchitecturalAbsurdity: absurdity,
            ActuallyWorks: works,
            SatiricalPresentation: presentation,
            WeightedScore: weighted,
            RecommendFlagTooSimple: flagTooSimple,
            ConfidencePercent: confidence,
            VerdictLabel: verdictLabel,
            Critique: critique,
            ModelInfo: modelInfo
        );
    }

    private static string BuildCritique(SubmissionItem sub, double weighted, bool tooSimple)
    {
        if (tooSimple)
        {
            return $"AI Judge detected dangerously practical engineering ({sub.TechStack.Count} stack item(s), ${sub.EstimatedMonthlyCloudBill}/mo). Needs at least 4 microservices, a message broker, and questionable YAML before entering the arena.";
        }

        if (weighted >= 90)
        {
            return $"Magnificent architectural excess! With {sub.TechStack.Count} technologies and an estimated ${sub.EstimatedMonthlyCloudBill:N0}/mo cloud burn, this solution gloriously refuses to be simple.";
        }

        if (weighted >= 80)
        {
            return $"Solidly over-engineered ({sub.TechStack.Count} stack layers, ${sub.EstimatedMonthlyCloudBill:N0}/mo). Adding an unnecessary GraphQL gateway or multi-region failover could push this into Gold territory.";
        }

        return $"Moderately complicated ({sub.TechStack.Count} stack layers). Functional, but the committee encourages at least two more containers and a gratuitous event bus.";
    }

    private static int ClampScore(float raw) => float.IsNaN(raw) || float.IsInfinity(raw)
        ? 75
        : Math.Clamp((int)Math.Round(raw), 10, 100);

    private static AiJudgeTrainingRow BuildRow(SubmissionItem sub)
    {
        var combined = $"{sub.Title} {string.Join(' ', sub.TechStack)} {sub.Justification}";
        var lower = combined.ToLowerInvariant();
        var simpleHits = SimpleKeywords.Count(k => lower.Contains(k, StringComparison.Ordinal));
        var enterpriseHits = EnterpriseKeywords.Count(k => lower.Contains(k, StringComparison.Ordinal));
        var wordCount = sub.Justification.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

        return new AiJudgeTrainingRow
        {
            TechStackCount = sub.TechStack.Count,
            LogCloudBill = (float)Math.Log10(Math.Max(1, sub.EstimatedMonthlyCloudBill + 1)),
            JustificationWordCount = wordCount,
            SimpleKeywordHits = simpleHits,
            EnterpriseKeywordHits = enterpriseHits
        };
    }

    private static TrainedModels? TryTrainModels()
    {
        try
        {
            // Single-threaded, compact numeric feature vector: trains in <50ms and uses <5 MB RAM on Render Free tier
            var ml = new MLContext(seed: 42);
            var samples = GetTrainingDataset();
            var data = ml.Data.LoadFromEnumerable(samples);

            var featurePipeline = ml.Transforms.Concatenate(
                    "Features",
                    nameof(AiJudgeTrainingRow.TechStackCount),
                    nameof(AiJudgeTrainingRow.LogCloudBill),
                    nameof(AiJudgeTrainingRow.JustificationWordCount),
                    nameof(AiJudgeTrainingRow.SimpleKeywordHits),
                    nameof(AiJudgeTrainingRow.EnterpriseKeywordHits))
                .Append(ml.Transforms.NormalizeMinMax("Features"));

            var complexityModel = featurePipeline
                .Append(ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
                {
                    LabelColumnName = nameof(AiJudgeTrainingRow.ComplexityScore),
                    FeatureColumnName = "Features",
                    MaximumNumberOfIterations = 40,
                    NumberOfThreads = 1
                }))
                .Fit(data);

            var absurdityModel = featurePipeline
                .Append(ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
                {
                    LabelColumnName = nameof(AiJudgeTrainingRow.AbsurdityScore),
                    FeatureColumnName = "Features",
                    MaximumNumberOfIterations = 40,
                    NumberOfThreads = 1
                }))
                .Fit(data);

            var worksModel = featurePipeline
                .Append(ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
                {
                    LabelColumnName = nameof(AiJudgeTrainingRow.WorksScore),
                    FeatureColumnName = "Features",
                    MaximumNumberOfIterations = 40,
                    NumberOfThreads = 1
                }))
                .Fit(data);

            var presentationModel = featurePipeline
                .Append(ml.Regression.Trainers.Sdca(new SdcaRegressionTrainer.Options
                {
                    LabelColumnName = nameof(AiJudgeTrainingRow.PresentationScore),
                    FeatureColumnName = "Features",
                    MaximumNumberOfIterations = 40,
                    NumberOfThreads = 1
                }))
                .Fit(data);

            var tooSimpleModel = featurePipeline
                .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(new SdcaLogisticRegressionBinaryTrainer.Options
                {
                    LabelColumnName = nameof(AiJudgeTrainingRow.IsTooSimple),
                    FeatureColumnName = "Features",
                    MaximumNumberOfIterations = 40,
                    NumberOfThreads = 1
                }))
                .Fit(data);

            return new TrainedModels(
                ml.Model.CreatePredictionEngine<AiJudgeTrainingRow, RegressionPrediction>(complexityModel),
                ml.Model.CreatePredictionEngine<AiJudgeTrainingRow, RegressionPrediction>(absurdityModel),
                ml.Model.CreatePredictionEngine<AiJudgeTrainingRow, RegressionPrediction>(worksModel),
                ml.Model.CreatePredictionEngine<AiJudgeTrainingRow, RegressionPrediction>(presentationModel),
                ml.Model.CreatePredictionEngine<AiJudgeTrainingRow, TooSimplePrediction>(tooSimpleModel),
                samples.Count
            );
        }
        catch
        {
            return null;
        }
    }

    private static List<AiJudgeTrainingRow> GetTrainingDataset() => new()
    {
        // High-overkill Gold Medal examples (stack, cloudBill, words, simpleHits, enterpriseHits -> scores, isTooSimple)
        MakeSample(6, 1840, 28, 0, 6, 97, 98, 86, 95, false),
        MakeSample(6, 3120, 27, 0, 6, 98, 96, 88, 94, false),
        MakeSample(5, 2490, 22, 0, 5, 96, 97, 90, 92, false),
        MakeSample(6, 2200, 25, 0, 6, 95, 95, 89, 91, false),
        MakeSample(6, 1950, 22, 0, 5, 93, 94, 85, 90, false),
        MakeSample(6, 4100, 24, 0, 6, 99, 98, 84, 96, false),
        MakeSample(5, 1400, 23, 0, 4, 92, 95, 87, 93, false),
        MakeSample(6, 1650, 24, 0, 5, 94, 96, 83, 92, false),
        MakeSample(6, 1280, 21, 0, 4, 91, 93, 88, 89, false),
        MakeSample(6, 3600, 21, 0, 5, 97, 96, 82, 94, false),

        // Solid Silver / Bronze overkill examples
        MakeSample(5, 640, 24, 0, 3, 88, 91, 89, 90, false),
        MakeSample(5, 420, 19, 0, 3, 84, 85, 88, 84, false),
        MakeSample(5, 380, 18, 0, 3, 82, 83, 90, 82, false),
        MakeSample(4, 510, 17, 0, 3, 85, 84, 86, 81, false),
        MakeSample(4, 490, 16, 0, 3, 83, 84, 87, 83, false),
        MakeSample(4, 310, 17, 0, 2, 81, 82, 88, 80, false),
        MakeSample(4, 240, 16, 0, 2, 78, 79, 86, 78, false),
        MakeSample(4, 290, 18, 0, 2, 80, 84, 85, 84, false),

        // Criminally Simple / Hall of Shame examples (IsTooSimple = true)
        MakeSample(1, 0, 14, 4, 0, 12, 10, 95, 20, true),
        MakeSample(1, 0, 14, 5, 0, 10, 10, 98, 15, true),
        MakeSample(2, 0, 13, 4, 0, 18, 15, 96, 22, true),
        MakeSample(2, 0, 13, 3, 0, 15, 14, 97, 18, true),
        MakeSample(1, 0, 14, 3, 0, 14, 12, 99, 20, true),
        MakeSample(1, 0, 11, 4, 0, 16, 15, 95, 19, true),
        MakeSample(1, 0, 11, 3, 0, 15, 14, 96, 18, true),
        MakeSample(1, 0, 11, 2, 0, 18, 16, 95, 22, true),
        MakeSample(2, 0, 12, 3, 0, 19, 17, 94, 24, true),
        MakeSample(2, 5, 14, 2, 0, 24, 22, 92, 28, true),
        MakeSample(1, 0, 12, 2, 0, 14, 12, 97, 20, true),
        MakeSample(2, 10, 13, 2, 0, 28, 25, 93, 30, true)
    };

    private static AiJudgeTrainingRow MakeSample(
        int stackCount,
        int cloudBill,
        int words,
        int simpleHits,
        int enterpriseHits,
        float complexity,
        float absurdity,
        float works,
        float presentation,
        bool isTooSimple) => new()
        {
            TechStackCount = stackCount,
            LogCloudBill = (float)Math.Log10(Math.Max(1, cloudBill + 1)),
            JustificationWordCount = words,
            SimpleKeywordHits = simpleHits,
            EnterpriseKeywordHits = enterpriseHits,
            ComplexityScore = complexity,
            AbsurdityScore = absurdity,
            WorksScore = works,
            PresentationScore = presentation,
            IsTooSimple = isTooSimple
        };

    private sealed class AiJudgeTrainingRow
    {
        public float TechStackCount { get; set; }
        public float LogCloudBill { get; set; }
        public float JustificationWordCount { get; set; }
        public float SimpleKeywordHits { get; set; }
        public float EnterpriseKeywordHits { get; set; }

        public float ComplexityScore { get; set; }
        public float AbsurdityScore { get; set; }
        public float WorksScore { get; set; }
        public float PresentationScore { get; set; }
        public bool IsTooSimple { get; set; }
    }

    private sealed class RegressionPrediction
    {
        [ColumnName("Score")]
        public float Score { get; set; }
    }

    private sealed class TooSimplePrediction
    {
        [ColumnName("PredictedLabel")]
        public bool PredictedLabel { get; set; }
        public float Probability { get; set; }
        public float Score { get; set; }
    }

    private sealed record TrainedModels(
        PredictionEngine<AiJudgeTrainingRow, RegressionPrediction> ComplexityEngine,
        PredictionEngine<AiJudgeTrainingRow, RegressionPrediction> AbsurdityEngine,
        PredictionEngine<AiJudgeTrainingRow, RegressionPrediction> WorksEngine,
        PredictionEngine<AiJudgeTrainingRow, RegressionPrediction> PresentationEngine,
        PredictionEngine<AiJudgeTrainingRow, TooSimplePrediction> TooSimpleEngine,
        int SampleCount
    );
}
