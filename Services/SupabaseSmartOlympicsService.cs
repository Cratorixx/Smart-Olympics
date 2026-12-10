using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using System.Text.Json.Serialization;
using SmartOlympics.Models;

namespace SmartOlympics.Services;

/// <summary>
/// Persistent Supabase PostgreSQL implementation of ISmartOlympicsService via PostgREST.
/// Uses the public anon key with Row Level Security (RLS) policies configured in supabase_schema.sql.
/// </summary>
public sealed class SupabaseSmartOlympicsService : ISmartOlympicsService
{
    private const string ActiveAthleteHandle = "@byte_alchemist";

    private static readonly IReadOnlyList<JudgingCriterion> DefaultCriteria = new List<JudgingCriterion>
    {
        new("Unnecessary Complexity", 40, "Depth of architectural layers, indirection, and gratuitous protocols.", "#F06060"),
        new("Architectural Absurdity", 30, "Pure comedic brilliance of choosing wildly disproportionate tools.", "#8DBFB2"),
        new("Actually Works (Somehow)", 20, "Despite 14 moving parts, the trivial problem is genuinely solved.", "#F3B562"),
        new("Satirical Documentation", 10, "Deadpan enterprise README, diagrams, and fake SLA guarantees.", "#5C4C51")
    };

    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true
    };

    private readonly HttpClient _http;
    private readonly ILogger<SupabaseSmartOlympicsService> _logger;

    public SupabaseSmartOlympicsService(
        HttpClient http,
        IConfiguration configuration,
        ILogger<SupabaseSmartOlympicsService> logger)
    {
        _http = http;
        _logger = logger;

        var url = (Environment.GetEnvironmentVariable("SUPABASE_URL")
                   ?? configuration["Supabase:Url"]
                   ?? string.Empty).Trim().TrimEnd('/');
        var anonKey = (Environment.GetEnvironmentVariable("SUPABASE_ANON_KEY")
                       ?? configuration["Supabase:AnonKey"]
                       ?? string.Empty).Trim();

        if (string.IsNullOrWhiteSpace(url) || string.IsNullOrWhiteSpace(anonKey))
        {
            throw new InvalidOperationException("SUPABASE_URL and SUPABASE_ANON_KEY must be configured.");
        }

        _http.BaseAddress = new Uri($"{url}/rest/v1/");
        _http.DefaultRequestHeaders.Clear();
        _http.DefaultRequestHeaders.Add("apikey", anonKey);
        _http.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", anonKey);
        _http.DefaultRequestHeaders.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
    }

    public async Task<IReadOnlyList<TelemetryMetric>> GetTelemetryMetricsAsync()
    {
        var shameEntries = await GetHallOfShameAsync();
        return new List<TelemetryMetric>
        {
            new("14,820", "Avg. Lines of Code for \"Hello World\"", "sage"),
            new("$4,920/mo", "Peak Cloud Bill for an Even/Odd Checker", "marigold"),
            new("99.4%", "Highest Recorded Overkill Index", "coral"),
            new((315 + shameEntries.Count).ToString(), "Disqualifications for \"Being Reasonable\"", "coral")
        };
    }

    public async Task<IReadOnlyList<AnnouncementItem>> GetAnnouncementsAsync()
    {
        var rows = await GetListAsync<AnnouncementRow>("announcements?select=*&order=sort_order.asc");
        return rows.Select(r => new AnnouncementItem(r.Id, r.Tag, r.Title, r.Summary, r.PostedAt, r.AccentColor)).ToList();
    }

    public async Task<IReadOnlyList<ChallengeItem>> GetChallengesAsync(
        ChallengeCategory category = ChallengeCategory.All,
        string? search = null)
    {
        var rows = await GetListAsync<ChallengeRow>("challenges?select=*&order=code.asc");
        IEnumerable<ChallengeItem> query = rows.Select(MapChallenge);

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

        return query.ToList();
    }

    public async Task<IReadOnlyList<ChallengeItem>> GetFeaturedChallengesAsync()
    {
        var rows = await GetListAsync<ChallengeRow>("challenges?select=*&is_featured=eq.true&order=code.asc");
        return rows.Select(MapChallenge).ToList();
    }

    public async Task<ChallengeItem?> GetChallengeByIdAsync(string id)
    {
        var encoded = Uri.EscapeDataString(id);
        var rows = await GetListAsync<ChallengeRow>($"challenges?select=*&id=eq.{encoded}&limit=1");
        return rows.Count > 0 ? MapChallenge(rows[0]) : null;
    }

    public async Task<IReadOnlyList<SubmissionItem>> GetJudgingQueueAsync()
    {
        var rows = await GetListAsync<SubmissionRow>(
            "submissions?select=*&status=eq.PendingReview&order=submitted_at.desc");
        return rows.Select(MapSubmission).ToList();
    }

    public async Task<SubmissionItem> SubmitSolutionAsync(SubmissionFormModel form)
    {
        var challenge = await GetChallengeByIdAsync(form.ChallengeId)
                        ?? (await GetChallengesAsync()).First();

        var tags = form.TechStackCsv
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Take(8)
            .ToArray();

        var justification = form.Justification.Trim();
        var summary = justification.Length > 170
            ? justification[..170].TrimEnd() + "..."
            : justification;

        var payload = new SubmissionRow
        {
            Id = $"sub-{Random.Shared.Next(200, 99999)}",
            ChallengeId = challenge.Id,
            ChallengeCode = challenge.Code,
            ChallengeTitle = challenge.Title,
            Title = form.Title.Trim(),
            AuthorHandle = ActiveAthleteHandle,
            Summary = summary,
            Justification = justification,
            TechStack = tags.Length > 0 ? tags : new[] { "Microservices", "YAML" },
            RepoUrl = form.RepoUrl.Trim(),
            EstimatedMonthlyCloudBill = form.EstimatedMonthlyCloudBill,
            SubmittedAt = DateTime.UtcNow,
            Status = nameof(SubmissionStatus.PendingReview),
            PeerOverkillScore = 0,
            PeerVotesCount = 0,
            AwardedMedal = null
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "submissions");
        req.Headers.Add("Prefer", "return=representation");
        req.Content = JsonContent.Create(payload);

        using var resp = await _http.SendAsync(req);
        await EnsureSuccessAsync(resp, "create submission");

        var created = await resp.Content.ReadFromJsonAsync<List<SubmissionRow>>(JsonOptions);
        return created is { Count: > 0 } ? MapSubmission(created[0]) : MapSubmission(payload);
    }

    public async Task<bool> ScoreSubmissionAsync(string submissionId, PeerScoreInput score)
    {
        var encoded = Uri.EscapeDataString(submissionId);
        var rows = await GetListAsync<SubmissionRow>($"submissions?select=*&id=eq.{encoded}&limit=1");
        if (rows.Count == 0) return false;

        var sub = rows[0];
        var newWeighted = score.WeightedScore;
        double updatedScore = sub.PeerVotesCount == 0
            ? newWeighted
            : Math.Round(((sub.PeerOverkillScore * sub.PeerVotesCount) + newWeighted) / (sub.PeerVotesCount + 1), 1);

        var updatedVotes = sub.PeerVotesCount + 1;
        var medal = updatedScore switch
        {
            >= 92 => "GOLD MEDAL",
            >= 82 => "SILVER MEDAL",
            _ => "BRONZE MEDAL"
        };

        var patch = new
        {
            peer_overkill_score = updatedScore,
            peer_votes_count = updatedVotes,
            status = nameof(SubmissionStatus.Approved),
            awarded_medal = medal
        };

        await PatchAsync($"submissions?id=eq.{encoded}", patch, "score submission");
        return true;
    }

    public async Task<ShameEntry?> FlagTooSimpleAsync(string submissionId, string? customRoast = null)
    {
        var encoded = Uri.EscapeDataString(submissionId);
        var rows = await GetListAsync<SubmissionRow>($"submissions?select=*&id=eq.{encoded}&limit=1");
        if (rows.Count == 0) return null;

        var sub = rows[0];

        // 1. Mark submission as HallOfShame
        await PatchAsync(
            $"submissions?id=eq.{encoded}",
            new { status = nameof(SubmissionStatus.HallOfShame), awarded_medal = "DISQUALIFIED" },
            "disqualify submission");

        // 2. Insert Hall of Shame record linked via submission_id FK
        var shameRow = new ShameRow
        {
            Id = $"shame-{Random.Shared.Next(100, 99999)}",
            SubmissionId = sub.Id,
            Badge = "FLAGGED: TOO SIMPLE",
            AuthorHandle = sub.AuthorHandle,
            ChallengeCode = sub.ChallengeCode,
            OffendingTitle = sub.Title,
            JudgeRoast = string.IsNullOrWhiteSpace(customRoast)
                ? "Peer judges unanimously ruled this architecture dangerously practical and suspiciously maintainable. Sent directly to the Hall of Shame."
                : customRoast.Trim(),
            RespectsPaid = 1,
            DisqualifiedAt = DateTime.UtcNow
        };

        using var req = new HttpRequestMessage(HttpMethod.Post, "shame_entries");
        req.Headers.Add("Prefer", "return=representation");
        req.Content = JsonContent.Create(shameRow);

        using var resp = await _http.SendAsync(req);
        await EnsureSuccessAsync(resp, "create Hall of Shame entry");

        // 3. Increment active athlete's shame_strikes if they authored it
        if (sub.AuthorHandle.Equals(ActiveAthleteHandle, StringComparison.OrdinalIgnoreCase))
        {
            var profile = await GetUserProfileAsync();
            var encodedHandle = Uri.EscapeDataString(ActiveAthleteHandle);
            await PatchAsync(
                $"user_profiles?handle=eq.{encodedHandle}",
                new { shame_strikes = profile.ShameStrikes + 1 },
                "increment shame strikes");
        }

        var created = await resp.Content.ReadFromJsonAsync<List<ShameRow>>(JsonOptions);
        return created is { Count: > 0 } ? MapShame(created[0]) : MapShame(shameRow);
    }

    public async Task<bool> DeleteSubmissionAsync(string submissionId)
    {
        var encoded = Uri.EscapeDataString(submissionId);
        using var req = new HttpRequestMessage(HttpMethod.Delete, $"submissions?id=eq.{encoded}");
        req.Headers.Add("Prefer", "return=representation");

        using var resp = await _http.SendAsync(req);
        await EnsureSuccessAsync(resp, "delete submission");

        var deleted = await resp.Content.ReadFromJsonAsync<List<SubmissionRow>>(JsonOptions);
        return deleted is { Count: > 0 };
    }

    public async Task<IReadOnlyList<LeaderboardEntry>> GetLeaderboardAsync()
    {
        var rows = await GetListAsync<LeaderboardRow>("leaderboard_entries?select=*&order=rank.asc");
        return rows.Select(r => new LeaderboardEntry(
            r.Rank,
            r.Handle,
            r.DisplayName,
            r.SignatureSolution,
            r.GoldMedals,
            r.SilverMedals,
            r.BronzeMedals,
            r.AvgMonthlyCloudCost,
            r.OverkillScore)).ToList();
    }

    public async Task<IReadOnlyList<ShameEntry>> GetHallOfShameAsync()
    {
        var rows = await GetListAsync<ShameRow>("shame_entries?select=*&order=disqualified_at.desc");
        return rows.Select(MapShame).ToList();
    }

    public async Task<int> PayRespectsAsync(string shameId)
    {
        var encoded = Uri.EscapeDataString(shameId);
        var rows = await GetListAsync<ShameRow>($"shame_entries?select=*&id=eq.{encoded}&limit=1");
        if (rows.Count == 0) return 0;

        var nextCount = rows[0].RespectsPaid + 1;
        await PatchAsync($"shame_entries?id=eq.{encoded}", new { respects_paid = nextCount }, "pay respects");
        return nextCount;
    }

    public async Task<UserProfileModel> GetUserProfileAsync()
    {
        var encoded = Uri.EscapeDataString(ActiveAthleteHandle);
        var rows = await GetListAsync<UserProfileRow>($"user_profiles?select=*&handle=eq.{encoded}&limit=1");
        if (rows.Count == 0)
        {
            return new UserProfileModel();
        }

        var r = rows[0];
        return new UserProfileModel
        {
            Handle = r.Handle,
            DisplayName = r.DisplayName,
            Initials = r.Initials,
            Title = r.Title,
            Bio = r.Bio,
            GlobalRank = r.GlobalRank,
            GoldMedals = r.GoldMedals,
            SilverMedals = r.SilverMedals,
            BronzeMedals = r.BronzeMedals,
            ShameStrikes = r.ShameStrikes,
            EarnedBadges = r.EarnedBadges?.ToList() ?? new List<string>()
        };
    }

    public async Task<IReadOnlyList<SubmissionItem>> GetUserSubmissionsAsync()
    {
        var encoded = Uri.EscapeDataString(ActiveAthleteHandle);
        var rows = await GetListAsync<SubmissionRow>(
            $"submissions?select=*&author_handle=eq.{encoded}&order=submitted_at.desc");
        return rows.Select(MapSubmission).ToList();
    }

    public async Task<UserProfileModel> UpdateUserProfileAsync(ProfileEditModel edit)
    {
        var encoded = Uri.EscapeDataString(ActiveAthleteHandle);
        var patch = new
        {
            display_name = edit.DisplayName.Trim(),
            title = edit.Title.Trim(),
            bio = edit.Bio.Trim()
        };

        await PatchAsync($"user_profiles?handle=eq.{encoded}", patch, "update user profile");
        return await GetUserProfileAsync();
    }

    private async Task<List<T>> GetListAsync<T>(string relativeUri)
    {
        using var resp = await _http.GetAsync(relativeUri);
        await EnsureSuccessAsync(resp, $"fetch {relativeUri}");
        return await resp.Content.ReadFromJsonAsync<List<T>>(JsonOptions) ?? new List<T>();
    }

    private async Task PatchAsync(string relativeUri, object payload, string actionDescription)
    {
        var json = JsonSerializer.Serialize(payload);
        using var req = new HttpRequestMessage(HttpMethod.Patch, relativeUri)
        {
            Content = new StringContent(json, Encoding.UTF8, "application/json")
        };
        using var resp = await _http.SendAsync(req);
        await EnsureSuccessAsync(resp, actionDescription);
    }

    private async Task EnsureSuccessAsync(HttpResponseMessage resp, string actionDescription)
    {
        if (resp.IsSuccessStatusCode) return;
        var body = await resp.Content.ReadAsStringAsync();
        _logger.LogError("Supabase failed to {Action} ({StatusCode}): {Body}", actionDescription, (int)resp.StatusCode, body);
        throw new InvalidOperationException($"Database request failed while trying to {actionDescription}. Please try again.");
    }

    private static ChallengeItem MapChallenge(ChallengeRow r) => new(
        Id: r.Id,
        Code: r.Code,
        Title: r.Title,
        ShortObjective: r.ShortObjective,
        ProblemStatement: r.ProblemStatement,
        Category: Enum.TryParse<ChallengeCategory>(r.Category, true, out var cat) ? cat : ChallengeCategory.DistributedSystems,
        Difficulty: Enum.TryParse<DifficultyLevel>(r.Difficulty, true, out var diff) ? diff : DifficultyLevel.Absurd,
        OverkillMultiplier: r.OverkillMultiplier,
        PrimaryConstraint: r.PrimaryConstraint,
        RulesAndConstraints: r.RulesAndConstraints ?? Array.Empty<string>(),
        SubmissionGuidelines: r.SubmissionGuidelines,
        Criteria: DefaultCriteria,
        SubmissionCount: r.SubmissionCount,
        IsFeatured: r.IsFeatured
    );

    private static SubmissionItem MapSubmission(SubmissionRow r) => new()
    {
        Id = r.Id,
        ChallengeId = r.ChallengeId,
        ChallengeCode = r.ChallengeCode,
        ChallengeTitle = r.ChallengeTitle,
        Title = r.Title,
        AuthorHandle = r.AuthorHandle,
        Summary = r.Summary,
        Justification = r.Justification,
        TechStack = r.TechStack?.ToList() ?? new List<string>(),
        RepoUrl = r.RepoUrl,
        EstimatedMonthlyCloudBill = r.EstimatedMonthlyCloudBill,
        SubmittedAt = r.SubmittedAt.ToLocalTime(),
        Status = Enum.TryParse<SubmissionStatus>(r.Status, true, out var status) ? status : SubmissionStatus.PendingReview,
        PeerOverkillScore = r.PeerOverkillScore,
        PeerVotesCount = r.PeerVotesCount,
        AwardedMedal = r.AwardedMedal
    };

    private static ShameEntry MapShame(ShameRow r) => new()
    {
        Id = r.Id,
        Badge = r.Badge,
        AuthorHandle = r.AuthorHandle,
        ChallengeCode = r.ChallengeCode,
        OffendingTitle = r.OffendingTitle,
        JudgeRoast = r.JudgeRoast,
        RespectsPaid = r.RespectsPaid,
        DisqualifiedAt = r.DisqualifiedAt.ToLocalTime()
    };

    private sealed class AnnouncementRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("tag")] public string Tag { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("summary")] public string Summary { get; set; } = string.Empty;
        [JsonPropertyName("posted_at")] public string PostedAt { get; set; } = string.Empty;
        [JsonPropertyName("accent_color")] public string AccentColor { get; set; } = "sage";
    }

    private sealed class ChallengeRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("code")] public string Code { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("short_objective")] public string ShortObjective { get; set; } = string.Empty;
        [JsonPropertyName("problem_statement")] public string ProblemStatement { get; set; } = string.Empty;
        [JsonPropertyName("category")] public string Category { get; set; } = string.Empty;
        [JsonPropertyName("difficulty")] public string Difficulty { get; set; } = string.Empty;
        [JsonPropertyName("overkill_multiplier")] public double OverkillMultiplier { get; set; }
        [JsonPropertyName("primary_constraint")] public string PrimaryConstraint { get; set; } = string.Empty;
        [JsonPropertyName("rules_and_constraints")] public string[]? RulesAndConstraints { get; set; }
        [JsonPropertyName("submission_guidelines")] public string SubmissionGuidelines { get; set; } = string.Empty;
        [JsonPropertyName("submission_count")] public int SubmissionCount { get; set; }
        [JsonPropertyName("is_featured")] public bool IsFeatured { get; set; }
    }

    private sealed class SubmissionRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("challenge_id")] public string ChallengeId { get; set; } = string.Empty;
        [JsonPropertyName("challenge_code")] public string ChallengeCode { get; set; } = string.Empty;
        [JsonPropertyName("challenge_title")] public string ChallengeTitle { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("author_handle")] public string AuthorHandle { get; set; } = string.Empty;
        [JsonPropertyName("summary")] public string Summary { get; set; } = string.Empty;
        [JsonPropertyName("justification")] public string Justification { get; set; } = string.Empty;
        [JsonPropertyName("tech_stack")] public string[]? TechStack { get; set; }
        [JsonPropertyName("repo_url")] public string RepoUrl { get; set; } = string.Empty;
        [JsonPropertyName("estimated_monthly_cloud_bill")] public int EstimatedMonthlyCloudBill { get; set; }
        [JsonPropertyName("submitted_at")] public DateTime SubmittedAt { get; set; }
        [JsonPropertyName("status")] public string Status { get; set; } = string.Empty;
        [JsonPropertyName("peer_overkill_score")] public double PeerOverkillScore { get; set; }
        [JsonPropertyName("peer_votes_count")] public int PeerVotesCount { get; set; }
        [JsonPropertyName("awarded_medal")] public string? AwardedMedal { get; set; }
    }

    private sealed class ShameRow
    {
        [JsonPropertyName("id")] public string Id { get; set; } = string.Empty;
        [JsonPropertyName("submission_id")] public string? SubmissionId { get; set; }
        [JsonPropertyName("badge")] public string Badge { get; set; } = string.Empty;
        [JsonPropertyName("author_handle")] public string AuthorHandle { get; set; } = string.Empty;
        [JsonPropertyName("challenge_code")] public string ChallengeCode { get; set; } = string.Empty;
        [JsonPropertyName("offending_title")] public string OffendingTitle { get; set; } = string.Empty;
        [JsonPropertyName("judge_roast")] public string JudgeRoast { get; set; } = string.Empty;
        [JsonPropertyName("respects_paid")] public int RespectsPaid { get; set; }
        [JsonPropertyName("disqualified_at")] public DateTime DisqualifiedAt { get; set; }
    }

    private sealed class LeaderboardRow
    {
        [JsonPropertyName("rank")] public int Rank { get; set; }
        [JsonPropertyName("handle")] public string Handle { get; set; } = string.Empty;
        [JsonPropertyName("display_name")] public string DisplayName { get; set; } = string.Empty;
        [JsonPropertyName("signature_solution")] public string SignatureSolution { get; set; } = string.Empty;
        [JsonPropertyName("gold_medals")] public int GoldMedals { get; set; }
        [JsonPropertyName("silver_medals")] public int SilverMedals { get; set; }
        [JsonPropertyName("bronze_medals")] public int BronzeMedals { get; set; }
        [JsonPropertyName("avg_monthly_cloud_cost")] public int AvgMonthlyCloudCost { get; set; }
        [JsonPropertyName("overkill_score")] public double OverkillScore { get; set; }
    }

    private sealed class UserProfileRow
    {
        [JsonPropertyName("handle")] public string Handle { get; set; } = string.Empty;
        [JsonPropertyName("display_name")] public string DisplayName { get; set; } = string.Empty;
        [JsonPropertyName("initials")] public string Initials { get; set; } = string.Empty;
        [JsonPropertyName("title")] public string Title { get; set; } = string.Empty;
        [JsonPropertyName("bio")] public string Bio { get; set; } = string.Empty;
        [JsonPropertyName("global_rank")] public int GlobalRank { get; set; }
        [JsonPropertyName("gold_medals")] public int GoldMedals { get; set; }
        [JsonPropertyName("silver_medals")] public int SilverMedals { get; set; }
        [JsonPropertyName("bronze_medals")] public int BronzeMedals { get; set; }
        [JsonPropertyName("shame_strikes")] public int ShameStrikes { get; set; }
        [JsonPropertyName("earned_badges")] public string[]? EarnedBadges { get; set; }
    }
}
