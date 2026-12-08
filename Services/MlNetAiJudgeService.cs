using Microsoft.ML;
using Microsoft.ML.Data;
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

    private readonly object _predictLock = new();
    private readonly Lazy<TrainedModels> _models;

    public MlNetAiJudgeService()
    {
        _models = new Lazy<TrainedModels>(TrainModels, LazyThreadSafetyMode.ExecutionAndPublication);
    }

    public Task<AiJudgeEvaluation> EvaluateSubmissionAsync(SubmissionItem submission)
    {
        var input = BuildRow(submission);
        var models = _models.Value;

        int complexity;
        int absurdity;
        int works;
        int presentation;
        bool flagTooSimple;
        float tooSimpleProb;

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

        string critique = BuildCritique(submission, input, weighted, flagTooSimple);

        return Task.FromResult(new AiJudgeEvaluation(
            UnnecessaryComplexity: complexity,
            ArchitecturalAbsurdity: absurdity,
            ActuallyWorks: works,
            SatiricalPresentation: presentation,
            WeightedScore: weighted,
            RecommendFlagTooSimple: flagTooSimple,
            ConfidencePercent: confidence,
            VerdictLabel: verdictLabel,
            Critique: critique,
            ModelInfo: $"ML.NET SDCA Multi-Model ({models.SampleCount} training entries)"
        ));
    }

    private static string BuildCritique(SubmissionItem sub, AiJudgeTrainingRow row, double weighted, bool tooSimple)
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

    private static int ClampScore(float raw) => Math.Clamp((int)Math.Round(raw), 10, 100);

    private static AiJudgeTrainingRow BuildRow(SubmissionItem sub)
    {
        var combined = $"{sub.Title} {string.Join(' ', sub.TechStack)} {sub.Justification}";
        var lower = combined.ToLowerInvariant();
        var simpleHits = SimpleKeywords.Count(k => lower.Contains(k, StringComparison.Ordinal));
        var wordCount = sub.Justification.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

        return new AiJudgeTrainingRow
        {
            CombinedText = combined,
            TechStackCount = sub.TechStack.Count,
            LogCloudBill = (float)Math.Log10(Math.Max(1, sub.EstimatedMonthlyCloudBill + 1)),
            JustificationWordCount = wordCount,
            SimpleKeywordHits = simpleHits
        };
    }

    private static TrainedModels TrainModels()
    {
        var ml = new MLContext(seed: 42);
        var samples = GetTrainingDataset();
        var data = ml.Data.LoadFromEnumerable(samples);

        var featurizer = ml.Transforms.Text.FeaturizeText("TextFeatures", nameof(AiJudgeTrainingRow.CombinedText))
            .Append(ml.Transforms.Concatenate(
                "Features",
                "TextFeatures",
                nameof(AiJudgeTrainingRow.TechStackCount),
                nameof(AiJudgeTrainingRow.LogCloudBill),
                nameof(AiJudgeTrainingRow.JustificationWordCount),
                nameof(AiJudgeTrainingRow.SimpleKeywordHits)));

        var complexityModel = featurizer
            .Append(ml.Regression.Trainers.Sdca(labelColumnName: nameof(AiJudgeTrainingRow.ComplexityScore), featureColumnName: "Features"))
            .Fit(data);

        var absurdityModel = featurizer
            .Append(ml.Regression.Trainers.Sdca(labelColumnName: nameof(AiJudgeTrainingRow.AbsurdityScore), featureColumnName: "Features"))
            .Fit(data);

        var worksModel = featurizer
            .Append(ml.Regression.Trainers.Sdca(labelColumnName: nameof(AiJudgeTrainingRow.WorksScore), featureColumnName: "Features"))
            .Fit(data);

        var presentationModel = featurizer
            .Append(ml.Regression.Trainers.Sdca(labelColumnName: nameof(AiJudgeTrainingRow.PresentationScore), featureColumnName: "Features"))
            .Fit(data);

        var tooSimpleModel = featurizer
            .Append(ml.BinaryClassification.Trainers.SdcaLogisticRegression(labelColumnName: nameof(AiJudgeTrainingRow.IsTooSimple), featureColumnName: "Features"))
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

    private static List<AiJudgeTrainingRow> GetTrainingDataset() => new()
    {
        // High-overkill Gold Medal examples
        MakeSample("DeepParity-7B Distributed Transformer IsEven PyTorch Kubernetes Redis Cluster gRPC Terraform Envoy Converts integer to audio waveform transcribes text queries 7B model enterprise parity assurance observability distributed tracing", 6, 1840, 28, 0, 97, 98, 86, 95, false),
        MakeSample("OrbitalGreet-Fabric 14-Pod Service Mesh Hello World Kubernetes Apache Kafka Istio GraphQL Prometheus Go Splits Hello and World into independent bounded contexts streams characters through Kafka partitions horizontal scaling", 6, 3120, 27, 0, 98, 96, 88, 94, false),
        MakeSample("Orbital Hello World Mesh 14 Pods Helm Terraform Kafka Rust Grafana Multi-cluster greeting pipeline with Terraform-provisioned DNS failover dedicated availability zone for exclamation mark", 5, 2490, 22, 0, 96, 97, 90, 92, false),
        MakeSample("HyperScale Event-Sourced 1+1 Calculator gRPC GraphQL Federation Kafka PostgreSQL Kubernetes Prometheus Separate AdditionService LeftOperandService RightOperandService immutable domain events circuit breakers enterprise rigor", 6, 2200, 25, 0, 95, 95, 89, 91, false),
        MakeSample("Multi-Region Satellite 5-Second Timer MQTT AWS Lambda Terraform Redis Kubernetes Grafana Each second ticked by different cloud region failover cluster telemetry packets", 6, 1950, 22, 0, 93, 94, 85, 90, false),
        MakeSample("Enterprise FizzBuzz Service Mesh 12 Microservices Istio Kafka Envoy Rust Terraform Decoupled Fizz and Buzz bounded contexts zero-trust mTLS distributed tracing SLA", 6, 4100, 24, 0, 99, 98, 84, 96, false),
        MakeSample("Quantum Monte Carlo Todo Checkbox WebAssembly Rust Redux Kafka GraphQL Runs 100000 simulated trials before collapsing checkbox superposition convergence chart state machine orchestration", 5, 1400, 23, 0, 92, 95, 87, 93, false),
        MakeSample("Zero-Trust Blockchain Login Button Solidity IPFS Kubernetes GraphQL Redis WebWorkers Mines cryptographic proof of work before submitting form gas receipt audit trail", 6, 1650, 24, 0, 94, 96, 83, 92, false),
        MakeSample("Distributed Consensus Light Switch Raft Etcd Kubernetes Go Prometheus Grafana Three validator nodes must agree before toggling CSS class high availability", 6, 1280, 21, 0, 91, 93, 88, 89, false),
        MakeSample("AI-Orchestrated Hello World Pipeline TensorFlow Airflow Spark Snowflake Docker Kubernetes Runs ETL batch job to generate greeting string enterprise governance", 6, 3600, 21, 0, 97, 96, 82, 94, false),

        // Solid Silver / Bronze overkill examples
        MakeSample("DarkChain L2 Zero-Knowledge Proof Theme Switcher WebWorkers SHA-256 Blazor IndexedDB Tailwind CSS Mines proof of work across 3 validator nodes before flipping background color PDF gas receipt", 5, 640, 24, 0, 88, 91, 89, 90, false),
        MakeSample("Microservice Counter Button Docker RabbitMQ Redis Nodejs Nginx Separate increment and read services with asynchronous queue and cache invalidation", 5, 420, 19, 0, 84, 85, 88, 84, false),
        MakeSample("GraphQL Federated Temperature Converter GraphQL Apollo Docker Redis TypeScript Converts Celsius to Fahrenheit through federated schema and caching layer", 5, 380, 18, 0, 82, 83, 90, 82, false),
        MakeSample("Kubernetes CronJob Greeting Service Kubernetes Helm Docker Nginx Prints greeting string via scheduled pod job and log aggregator", 4, 510, 17, 0, 85, 84, 86, 81, false),
        MakeSample("Event-Driven Palindrome Checker Kafka SpringBoot Docker PostgreSQL Publishes each character as event and reconstructs palindrome asynchronously", 4, 490, 16, 0, 83, 84, 87, 83, false),
        MakeSample("Serverless Multi-Queue String Reverser AWS SQS Lambda DynamoDB API Gateway Reverses a word using three queues and NoSQL persistence", 4, 310, 17, 0, 81, 82, 88, 80, false),
        MakeSample("Three-Container Stopwatch App Docker Compose Redis Express React Stores elapsed milliseconds in Redis cluster with websocket broadcast", 4, 240, 16, 0, 78, 79, 86, 78, false),
        MakeSample("Machine Learning Coin Flip Predictor ScikitLearn FastAPI Docker Nginx Trains logistic regression on previous flips to return heads or tails", 4, 290, 18, 0, 80, 84, 85, 84, false),

        // Criminally Simple / Hall of Shame examples (IsTooSimple = true)
        MakeSample("Simple IsEven Function C# Used return n % 2 == 0 modulo operator clean code one line fast and readable", 1, 0, 14, 4, 12, 10, 95, 20, true),
        MakeSample("Console Hello World C# Just used Console.WriteLine Hello World in 1 line no docker zero yaml simple", 1, 0, 14, 5, 10, 10, 98, 15, true),
        MakeSample("Basic Dark Mode Toggle CSS HTML Used localStorage and a simple CSS class toggle minimal clean code", 2, 0, 13, 4, 18, 15, 96, 22, true),
        MakeSample("Plain HTML Checkbox HTML JavaScript Just use input type='checkbox' with no state machine simple and fast", 2, 0, 13, 3, 15, 14, 97, 18, true),
        MakeSample("Sub-millisecond 1+1 Calculator C Added two integers directly with plus operator fast clean code minimal zero yaml", 1, 0, 14, 3, 14, 12, 99, 20, true),
        MakeSample("5-Second Timer with setTimeout JavaScript Used setTimeout for 5000ms simple clean code no docker", 1, 0, 11, 4, 16, 15, 95, 19, true),
        MakeSample("Task.Delay Countdown C# Used Task.Delay(5000) in a console app minimal one line solution", 1, 0, 11, 3, 15, 14, 96, 18, true),
        MakeSample("Clean Python FizzBuzz Python Simple for loop with modulo operator readable maintainable code", 1, 0, 11, 2, 18, 16, 95, 22, true),
        MakeSample("Single File Static Webpage HTML CSS Plain html file hosted for free simple minimal design", 2, 0, 12, 3, 19, 17, 94, 24, true),
        MakeSample("Direct SQL Query Counter SQLite Python Just increments an integer in a local file no docker simple", 2, 5, 14, 2, 24, 22, 92, 28, true),
        MakeSample("One-Line String Reverser JavaScript Used split reverse join in 1 line clean code fast", 1, 0, 12, 2, 14, 12, 97, 20, true),
        MakeSample("Minimal Express Hello Endpoint Nodejs Express Returns hello world from one route no docker simple", 2, 10, 13, 2, 28, 25, 93, 30, true)
    };

    private static AiJudgeTrainingRow MakeSample(
        string text,
        int stackCount,
        int cloudBill,
        int words,
        int simpleHits,
        float complexity,
        float absurdity,
        float works,
        float presentation,
        bool isTooSimple) => new()
        {
            CombinedText = text,
            TechStackCount = stackCount,
            LogCloudBill = (float)Math.Log10(Math.Max(1, cloudBill + 1)),
            JustificationWordCount = words,
            SimpleKeywordHits = simpleHits,
            ComplexityScore = complexity,
            AbsurdityScore = absurdity,
            WorksScore = works,
            PresentationScore = presentation,
            IsTooSimple = isTooSimple
        };

    private sealed class AiJudgeTrainingRow
    {
        public string CombinedText { get; set; } = string.Empty;
        public float TechStackCount { get; set; }
        public float LogCloudBill { get; set; }
        public float JustificationWordCount { get; set; }
        public float SimpleKeywordHits { get; set; }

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
