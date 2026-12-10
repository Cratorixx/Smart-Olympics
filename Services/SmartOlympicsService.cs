using SmartOlympics.Models;

namespace SmartOlympics.Services;

public class SmartOlympicsService : ISmartOlympicsService
{
    private readonly object _sync = new();
    private readonly List<AnnouncementItem> _announcements;
    private readonly List<ChallengeItem> _challenges;
    private readonly List<SubmissionItem> _submissions;
    private readonly List<LeaderboardEntry> _leaderboard;
    private readonly List<ShameEntry> _shameEntries;
    private readonly UserProfileModel _profile;

    public SmartOlympicsService()
    {
        var defaultCriteria = new List<JudgingCriterion>
        {
            new("Unnecessary Complexity", 40, "Depth of architectural layers, indirection, and gratuitous protocols.", "#F06060"),
            new("Architectural Absurdity", 30, "Pure comedic brilliance of choosing wildly disproportionate tools.", "#8DBFB2"),
            new("Actually Works (Somehow)", 20, "Despite 14 moving parts, the trivial problem is genuinely solved.", "#F3B562"),
            new("Satirical Documentation", 10, "Deadpan enterprise README, diagrams, and fake SLA guarantees.", "#5C4C51")
        };

        _announcements = new List<AnnouncementItem>
        {
            new("ann-1", "LIVE SEASON 4", "New Event Open: \"Hello World via Satellite Mesh\"",
                "Minimum 4 microservices, 1 message broker, and an orbital relay simulator required. Plain console output results in immediate Hall of Shame exile.",
                "2 hours ago", "coral"),
            new("ann-2", "JUDGING UPDATE", "Peer Judging Hall Queue Is Now Open",
                "Help evaluate 14 fresh over-engineered entries and flag any suspiciously clean code before the Season 4 medal ceremony.",
                "Yesterday", "sage"),
            new("ann-3", "RULE CLARIFICATION", "Modulo Operator (%) Officially Banned in CH-002",
                "Following multiple incidents of reasonable programming, the committee has permanently outlawed `%` in the IsEven() arena.",
                "3 days ago", "marigold")
        };

        _challenges = new List<ChallengeItem>
        {
            new(
                Id: "hello-world-satellite",
                Code: "CH-001",
                Title: "Hello World via Satellite Mesh",
                ShortObjective: "Print 'Hello World' using at least 4 microservices, Kafka, and a simulated orbital relay.",
                ProblemStatement: "Your objective is to display the string \"Hello, World!\" to the user. Direct console output or plain HTML rendering is strictly forbidden and results in immediate exile to the Hall of Shame. Route the greeting through an absurdly resilient, cloud-native distributed pipeline.",
                Category: ChallengeCategory.DistributedSystems,
                Difficulty: DifficultyLevel.EnterpriseNightmare,
                OverkillMultiplier: 9.8,
                PrimaryConstraint: "Min 5 Docker containers & 1 message broker",
                RulesAndConstraints: new[]
                {
                    "[REQ] Minimum of 4 decoupled microservices communicating asynchronously.",
                    "[REQ] At least one message broker (Kafka, RabbitMQ, or simulated carrier pigeon queue).",
                    "[REQ] Must include a health-check dashboard monitoring 'Hello' and 'World' separately.",
                    "[BAN] Using Console.WriteLine(\"Hello, World!\") directly triggers instant Hall of Shame."
                },
                SubmissionGuidelines: "Include a GitHub repository URL, an architecture overview (the more arrows the better), your estimated monthly cloud bill, and a satirical justification for why a 13-character string needed Kubernetes.",
                Criteria: defaultCriteria,
                SubmissionCount: 142,
                IsFeatured: true
            ),
            new(
                Id: "neural-net-iseven",
                Code: "CH-002",
                Title: "Neural Net IsEven()",
                ShortObjective: "Determine if a 1-digit integer is even using a custom ML pipeline and distributed cache.",
                ProblemStatement: "Given an integer between 0 and 9, return true if it is even and false if it is odd. Any arithmetic remainder, bitwise AND, or lookup table under 500MB is considered cowardly and disqualifying.",
                Category: ChallengeCategory.AiMlOverkill,
                Difficulty: DifficultyLevel.RubeGoldberg,
                OverkillMultiplier: 9.4,
                PrimaryConstraint: "Zero modulo (%) or bitwise (&) operators allowed",
                RulesAndConstraints: new[]
                {
                    "[REQ] Must involve at least one neural network, embedding model, or Monte Carlo classifier.",
                    "[REQ] Results must be cached in an external key-value store with a TTL policy.",
                    "[REQ] Must output a confidence interval alongside the boolean answer.",
                    "[BAN] Writing `n % 2 == 0` or `(n & 1) == 0` results in permanent Hall of Shame placement."
                },
                SubmissionGuidelines: "Provide your model architecture summary, inference latency (higher is funnier), and cloud GPU estimate.",
                Criteria: defaultCriteria,
                SubmissionCount: 98,
                IsFeatured: true
            ),
            new(
                Id: "blockchain-dark-mode",
                Code: "CH-003",
                Title: "Blockchain Dark Mode Toggle",
                ShortObjective: "Toggle a webpage theme only after reaching 3-node proof-of-work consensus.",
                ProblemStatement: "Build a theme switch that toggles between light and dark mode. However, user preferences cannot be trusted to localStorage—every click must mine a block and reach consensus across at least three validator nodes.",
                Category: ChallengeCategory.FrontendMadness,
                Difficulty: DifficultyLevel.Absurd,
                OverkillMultiplier: 8.9,
                PrimaryConstraint: "Min 3 consensus validator nodes per click",
                RulesAndConstraints: new[]
                {
                    "[REQ] Clicking the theme toggle must mine a SHA-256 nonce before CSS updates.",
                    "[REQ] Display a live block explorer showing every historical theme toggle.",
                    "[REQ] Emit a gas-fee receipt modal for switching to dark mode.",
                    "[BAN] Direct CSS class toggling without cryptographic proof is banned."
                },
                SubmissionGuidelines: "Share your live demo or repo and note the average watt-hours consumed per theme toggle.",
                Criteria: defaultCriteria,
                SubmissionCount: 76,
                IsFeatured: true
            ),
            new(
                Id: "microservice-calculator",
                Code: "CH-004",
                Title: "Microservice Calculator (1 + 1)",
                ShortObjective: "Compute 1 + 1 using gRPC, a GraphQL federation gateway, and event sourcing.",
                ProblemStatement: "Compute the sum of two single-digit integers. Addition must never occur inside the same process that received the request; each operand must travel through separate bounded contexts with full audit logging.",
                Category: ChallengeCategory.DistributedSystems,
                Difficulty: DifficultyLevel.EnterpriseNightmare,
                OverkillMultiplier: 9.6,
                PrimaryConstraint: "Total round-trip latency must exceed 800ms",
                RulesAndConstraints: new[]
                {
                    "[REQ] Separate AdditionService, LeftOperandService, and RightOperandService.",
                    "[REQ] Persist every arithmetic operation as an immutable domain event.",
                    "[REQ] Total latency must be at least 800ms to prove enterprise rigor.",
                    "[BAN] Native `+` inside a controller without an event bus is forbidden."
                },
                SubmissionGuidelines: "Document your bounded contexts, retry policies, and circuit breakers for adding 1 + 1.",
                Criteria: defaultCriteria,
                SubmissionCount: 114,
                IsFeatured: false
            ),
            new(
                Id: "quantum-todo-checkbox",
                Code: "CH-005",
                Title: "Quantum Todo Checkbox",
                ShortObjective: "Checking a todo box runs a Monte Carlo simulation in WebAssembly before updating state.",
                ProblemStatement: "Implement a single todo checkbox. Before the checkbox is allowed to enter the 'checked' state, it must collapse from a superposition via 100,000 simulated trials.",
                Category: ChallengeCategory.FrontendMadness,
                Difficulty: DifficultyLevel.RubeGoldberg,
                OverkillMultiplier: 8.7,
                PrimaryConstraint: "Must run a physics or Monte Carlo simulation",
                RulesAndConstraints: new[]
                {
                    "[REQ] Checkbox state must remain 'undetermined' while simulation runs.",
                    "[REQ] Include a live convergence chart for checking off 'Buy Milk'.",
                    "[BAN] Plain `<input type='checkbox' />` without state-machine orchestration."
                },
                SubmissionGuidelines: "Include a breakdown of your state machine transitions and simulation runtime.",
                Criteria: defaultCriteria,
                SubmissionCount: 63,
                IsFeatured: false
            ),
            new(
                Id: "smart-toaster-alarm",
                Code: "CH-006",
                Title: "Cloud-Native 5-Second Timer",
                ShortObjective: "Schedule a 5-second countdown using MQTT brokers and multi-region cloud functions.",
                ProblemStatement: "Count down 5 seconds and ring a bell. Local timers (`Task.Delay` or `setTimeout`) are strictly prohibited—each second must be ticked by a different cloud region.",
                Category: ChallengeCategory.HardwareIoT,
                Difficulty: DifficultyLevel.Absurd,
                OverkillMultiplier: 8.5,
                PrimaryConstraint: "At least 3 simulated cloud regions per countdown",
                RulesAndConstraints: new[]
                {
                    "[REQ] Each 1-second tick must publish an MQTT telemetry packet.",
                    "[REQ] Failover region required in case Second #3 experiences downtime.",
                    "[BAN] Local sleep/delay functions are strictly forbidden."
                },
                SubmissionGuidelines: "Submit your region failover diagram and MQTT topic hierarchy.",
                Criteria: defaultCriteria,
                SubmissionCount: 51,
                IsFeatured: false
            )
        };

        _submissions = new List<SubmissionItem>
        {
            new()
            {
                Id = "sub-101",
                ChallengeId = "neural-net-iseven",
                ChallengeCode = "CH-002",
                ChallengeTitle = "Neural Net IsEven()",
                Title = "DeepParity-7B: Distributed Transformer for Checking If 4 Is Even",
                AuthorHandle = "@byte_alchemist",
                Summary = "Converts the integer to an audio waveform, transcribes it back to text, queries a 7B model behind Envoy, and caches the boolean in a 3-node Redis cluster.",
                Justification = "Modulo operators lack observability, distributed tracing, and executive buy-in. By converting 4 into spoken audio and transcribing it back across 6 containers, we achieve enterprise-grade parity assurance.",
                TechStack = new() { "PyTorch", "Kubernetes", "Redis Cluster", "gRPC", "Terraform", "Envoy" },
                RepoUrl = "https://github.com/smart-olympics/deep-parity-7b",
                EstimatedMonthlyCloudBill = 1840,
                SubmittedAt = DateTime.Now.AddMinutes(-24),
                Status = SubmissionStatus.PendingReview,
                PeerOverkillScore = 96.4,
                PeerVotesCount = 12,
                AwardedMedal = "GOLD MEDAL"
            },
            new()
            {
                Id = "sub-102",
                ChallengeId = "hello-world-satellite",
                ChallengeCode = "CH-001",
                ChallengeTitle = "Hello World via Satellite Mesh",
                Title = "OrbitalGreet-Fabric: 14-Pod Service Mesh for Two Words",
                AuthorHandle = "@k8s_overlord",
                Summary = "Splits 'Hello' and 'World' into independent bounded contexts, streams each character through Kafka partitions, and reassembles them via GraphQL subscriptions.",
                Justification = "Coupling 'Hello' and 'World' inside a single string literal creates unacceptable blast radius. Decoupling every syllable ensures independent horizontal scaling during peak greeting traffic.",
                TechStack = new() { "Kubernetes", "Apache Kafka", "Istio", "GraphQL", "Prometheus", "Go" },
                RepoUrl = "https://github.com/smart-olympics/orbital-greet-fabric",
                EstimatedMonthlyCloudBill = 3120,
                SubmittedAt = DateTime.Now.AddHours(-2),
                Status = SubmissionStatus.PendingReview,
                PeerOverkillScore = 95.8,
                PeerVotesCount = 9,
                AwardedMedal = "GOLD MEDAL"
            },
            new()
            {
                Id = "sub-103",
                ChallengeId = "blockchain-dark-mode",
                ChallengeCode = "CH-003",
                ChallengeTitle = "Blockchain Dark Mode Toggle",
                Title = "DarkChain L2: Zero-Knowledge Proof Theme Switcher",
                AuthorHandle = "@async_sorcerer",
                Summary = "Mines a proof-of-work block across 3 WebWorker validator nodes before flipping `background-color` and prints a downloadable PDF gas receipt.",
                Justification = "What if a malicious actor flips your browser to light mode without consensus? DarkChain L2 brings cryptographic finality to CSS variables.",
                TechStack = new() { "WebWorkers", "SHA-256", "Blazor", "IndexedDB", "Tailwind CSS" },
                RepoUrl = "https://github.com/smart-olympics/darkchain-l2",
                EstimatedMonthlyCloudBill = 640,
                SubmittedAt = DateTime.Now.AddHours(-5),
                Status = SubmissionStatus.PendingReview,
                PeerOverkillScore = 91.2,
                PeerVotesCount = 7,
                AwardedMedal = "SILVER MEDAL"
            },
            new()
            {
                Id = "sub-104",
                ChallengeId = "hello-world-satellite",
                ChallengeCode = "CH-001",
                ChallengeTitle = "Hello World via Satellite Mesh",
                Title = "Orbital Hello World Mesh (14 Pods + Helm)",
                AuthorHandle = "@byte_alchemist",
                Summary = "Multi-cluster greeting pipeline with Terraform-provisioned DNS failover for the exclamation mark.",
                Justification = "The exclamation mark deserves its own dedicated availability zone.",
                TechStack = new() { "Terraform", "Helm", "Kafka", "Rust", "Grafana" },
                RepoUrl = "https://github.com/smart-olympics/orbital-hello-mesh",
                EstimatedMonthlyCloudBill = 2490,
                SubmittedAt = DateTime.Now.AddDays(-2),
                Status = SubmissionStatus.Approved,
                PeerOverkillScore = 99.4,
                PeerVotesCount = 31,
                AwardedMedal = "GOLD MEDAL"
            }
        };

        _leaderboard = new List<LeaderboardEntry>
        {
            new(1, "@byte_alchemist", "Alex Rivera", "DeepParity-7B IsEven() Transformer", 7, 2, 1, 1840, 99.4),
            new(2, "@k8s_overlord", "Maya Lin", "14-Cluster FizzBuzz Service Mesh", 5, 4, 2, 3120, 96.8),
            new(3, "@async_sorcerer", "Devon Brooks", "DarkChain L2 Consensus Toggle", 3, 3, 5, 640, 94.1),
            new(4, "@null_pointer_pro", "Sora Tanaka", "Quantum Monte Carlo Todo Checkbox", 2, 4, 3, 2190, 92.7),
            new(5, "@rust_evangelist", "Liam Vance", "Zero-Copy Microservice 1+1 Adder", 2, 2, 4, 1540, 91.3),
            new(6, "@yaml_whisperer", "Elena Cruz", "47-File Helm Chart for a Button Click", 1, 3, 2, 980, 89.8),
            new(7, "@cloud_bankrupt", "Noah Patel", "Multi-Region Satellite Hello World", 1, 1, 4, 4920, 88.4)
        };

        _shameEntries = new List<ShameEntry>
        {
            new()
            {
                Id = "shame-1",
                Badge = "CRIMINALLY SIMPLE",
                AuthorHandle = "@clean_coder99",
                ChallengeCode = "CH-002",
                OffendingTitle = "Solved IsEven() with `return n % 2 == 0;`",
                JudgeRoast = "Disqualified in 0.4 seconds. Zero Dockerfiles, zero YAML, zero ambition. Judges wept at the sheer practicality.",
                RespectsPaid = 1420,
                DisqualifiedAt = DateTime.Now.AddDays(-1)
            },
            new()
            {
                Id = "shame-2",
                Badge = "BUDGET APOCALYPSE",
                AuthorHandle = "@terraform_oops",
                ChallengeCode = "CH-001",
                OffendingTitle = "Infinite Auto-Scaling Hello World Loop",
                JudgeRoast = "Spawned 4,096 GPU instances to print one exclamation mark. Cloud billing alarms melted before the 'H' rendered.",
                RespectsPaid = 982,
                DisqualifiedAt = DateTime.Now.AddDays(-3)
            },
            new()
            {
                Id = "shame-3",
                Badge = "ACCIDENTALLY FAST",
                AuthorHandle = "@perf_nerd",
                ChallengeCode = "CH-004",
                OffendingTitle = "Sub-millisecond 1 + 1 Calculator in C",
                JudgeRoast = "Violated Challenge CH-004's mandatory 800ms minimum latency requirement by completing in 0.002ms. Completely unacceptable.",
                RespectsPaid = 645,
                DisqualifiedAt = DateTime.Now.AddDays(-4)
            }
        };

        _profile = new UserProfileModel();
    }

    public Task<IReadOnlyList<TelemetryMetric>> GetTelemetryMetricsAsync()
    {
        int shameCount;
        lock (_sync)
        {
            shameCount = _shameEntries.Count;
        }

        IReadOnlyList<TelemetryMetric> metrics = new List<TelemetryMetric>
        {
            new("14,820", "Avg. Lines of Code for \"Hello World\"", "sage"),
            new("$4,920/mo", "Peak Cloud Bill for an Even/Odd Checker", "marigold"),
            new("99.4%", "Highest Recorded Overkill Index", "coral"),
            new((315 + shameCount).ToString(), "Disqualifications for \"Being Reasonable\"", "coral")
        };
        return Task.FromResult(metrics);
    }

    public Task<IReadOnlyList<AnnouncementItem>> GetAnnouncementsAsync() =>
        Task.FromResult<IReadOnlyList<AnnouncementItem>>(_announcements);

    public Task<IReadOnlyList<ChallengeItem>> GetChallengesAsync(ChallengeCategory category = ChallengeCategory.All, string? search = null)
    {
        IEnumerable<ChallengeItem> query = _challenges;
        if (category != ChallengeCategory.All)
        {
            query = query.Where(c => c.Category == category);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(c =>
                c.Title.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.ShortObjective.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.PrimaryConstraint.Contains(term, StringComparison.OrdinalIgnoreCase) ||
                c.Code.Contains(term, StringComparison.OrdinalIgnoreCase));
        }

        return Task.FromResult<IReadOnlyList<ChallengeItem>>(query.ToList());
    }

    public Task<IReadOnlyList<ChallengeItem>> GetFeaturedChallengesAsync() =>
        Task.FromResult<IReadOnlyList<ChallengeItem>>(_challenges.Where(c => c.IsFeatured).ToList());

    public Task<ChallengeItem?> GetChallengeByIdAsync(string id) =>
        Task.FromResult(_challenges.FirstOrDefault(c => c.Id.Equals(id, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<SubmissionItem>> GetJudgingQueueAsync()
    {
        lock (_sync)
        {
            return Task.FromResult<IReadOnlyList<SubmissionItem>>(
                _submissions.Where(s => s.Status == SubmissionStatus.PendingReview)
                            .OrderByDescending(s => s.SubmittedAt)
                            .ToList());
        }
    }

    public Task<SubmissionItem> SubmitSolutionAsync(SubmissionFormModel form)
    {
        var challenge = _challenges.FirstOrDefault(c => c.Id == form.ChallengeId) ?? _challenges[0];
        var tags = form.TechStackCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToList();

        lock (_sync)
        {
            var item = new SubmissionItem
            {
                Id = $"sub-{Random.Shared.Next(200, 9999)}",
                ChallengeId = challenge.Id,
                ChallengeCode = challenge.Code,
                ChallengeTitle = challenge.Title,
                Title = form.Title.Trim(),
                AuthorHandle = _profile.Handle,
                Summary = form.Justification.Length > 170
                    ? form.Justification[..170].TrimEnd() + "..."
                    : form.Justification.Trim(),
                Justification = form.Justification.Trim(),
                TechStack = tags.Count > 0 ? tags : new List<string> { "Microservices", "YAML" },
                RepoUrl = form.RepoUrl.Trim(),
                EstimatedMonthlyCloudBill = form.EstimatedMonthlyCloudBill,
                SubmittedAt = DateTime.Now,
                Status = SubmissionStatus.PendingReview,
                PeerOverkillScore = 0,
                PeerVotesCount = 0
            };

            _submissions.Insert(0, item);
            return Task.FromResult(item);
        }
    }

    public Task<bool> ScoreSubmissionAsync(string submissionId, PeerScoreInput score)
    {
        lock (_sync)
        {
            var sub = _submissions.FirstOrDefault(s => s.Id == submissionId);
            if (sub is null) return Task.FromResult(false);

            var newWeighted = score.WeightedScore;
            if (sub.PeerVotesCount == 0)
            {
                sub.PeerOverkillScore = newWeighted;
            }
            else
            {
                sub.PeerOverkillScore = Math.Round(
                    ((sub.PeerOverkillScore * sub.PeerVotesCount) + newWeighted) / (sub.PeerVotesCount + 1), 1);
            }

            sub.PeerVotesCount++;
            sub.Status = SubmissionStatus.Approved;
            sub.AwardedMedal = sub.PeerOverkillScore switch
            {
                >= 92 => "GOLD MEDAL",
                >= 82 => "SILVER MEDAL",
                _ => "BRONZE MEDAL"
            };

            return Task.FromResult(true);
        }
    }

    public Task<ShameEntry?> FlagTooSimpleAsync(string submissionId, string? customRoast = null)
    {
        lock (_sync)
        {
            var sub = _submissions.FirstOrDefault(s => s.Id == submissionId);
            if (sub is null) return Task.FromResult<ShameEntry?>(null);

            sub.Status = SubmissionStatus.HallOfShame;
            sub.AwardedMedal = "DISQUALIFIED";

            var shame = new ShameEntry
            {
                Id = $"shame-{Random.Shared.Next(100, 9999)}",
                Badge = "FLAGGED: TOO SIMPLE",
                AuthorHandle = sub.AuthorHandle,
                ChallengeCode = sub.ChallengeCode,
                OffendingTitle = sub.Title,
                JudgeRoast = string.IsNullOrWhiteSpace(customRoast)
                    ? "Peer judges unanimously ruled this architecture dangerously practical and suspiciously maintainable. Sent directly to the Hall of Shame."
                    : customRoast.Trim(),
                RespectsPaid = 1,
                DisqualifiedAt = DateTime.Now
            };

            _shameEntries.Insert(0, shame);
            if (sub.AuthorHandle.Equals(_profile.Handle, StringComparison.OrdinalIgnoreCase))
            {
                _profile.ShameStrikes++;
            }

            return Task.FromResult<ShameEntry?>(shame);
        }
    }

    public Task<bool> DeleteSubmissionAsync(string submissionId)
    {
        lock (_sync)
        {
            var removed = _submissions.RemoveAll(s => s.Id == submissionId);
            return Task.FromResult(removed > 0);
        }
    }

    public Task<IReadOnlyList<LeaderboardEntry>> GetLeaderboardAsync() =>
        Task.FromResult<IReadOnlyList<LeaderboardEntry>>(_leaderboard.OrderBy(e => e.Rank).ToList());

    public Task<IReadOnlyList<ShameEntry>> GetHallOfShameAsync()
    {
        lock (_sync)
        {
            return Task.FromResult<IReadOnlyList<ShameEntry>>(_shameEntries.OrderByDescending(s => s.DisqualifiedAt).ToList());
        }
    }

    public Task<int> PayRespectsAsync(string shameId)
    {
        lock (_sync)
        {
            var entry = _shameEntries.FirstOrDefault(s => s.Id == shameId);
            if (entry is null) return Task.FromResult(0);
            entry.RespectsPaid++;
            return Task.FromResult(entry.RespectsPaid);
        }
    }

    public Task<UserProfileModel> GetUserProfileAsync()
    {
        lock (_sync)
        {
            return Task.FromResult(_profile);
        }
    }

    public Task<IReadOnlyList<SubmissionItem>> GetUserSubmissionsAsync()
    {
        lock (_sync)
        {
            return Task.FromResult<IReadOnlyList<SubmissionItem>>(
                _submissions.Where(s => s.AuthorHandle.Equals(_profile.Handle, StringComparison.OrdinalIgnoreCase))
                            .OrderByDescending(s => s.SubmittedAt)
                            .ToList());
        }
    }

    public Task<UserProfileModel> UpdateUserProfileAsync(ProfileEditModel edit)
    {
        lock (_sync)
        {
            _profile.DisplayName = edit.DisplayName.Trim();
            _profile.Title = edit.Title.Trim();
            _profile.Bio = edit.Bio.Trim();
            return Task.FromResult(_profile);
        }
    }
}
