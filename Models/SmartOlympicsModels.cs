using System.ComponentModel.DataAnnotations;

namespace SmartOlympics.Models;

public enum ChallengeCategory
{
    All,
    DistributedSystems,
    AiMlOverkill,
    FrontendMadness,
    HardwareIoT
}

public enum DifficultyLevel
{
    Absurd,
    RubeGoldberg,
    EnterpriseNightmare
}

public enum SubmissionStatus
{
    PendingReview,
    Approved,
    HallOfShame
}

public record TelemetryMetric(string Value, string Label, string AccentColor);

public record AnnouncementItem(
    string Id,
    string Tag,
    string Title,
    string Summary,
    string PostedAt,
    string AccentColor
);

public record JudgingCriterion(
    string Name,
    int WeightPercent,
    string Description,
    string BarColor
);

public record ChallengeItem(
    string Id,
    string Code,
    string Title,
    string ShortObjective,
    string ProblemStatement,
    ChallengeCategory Category,
    DifficultyLevel Difficulty,
    double OverkillMultiplier,
    string PrimaryConstraint,
    IReadOnlyList<string> RulesAndConstraints,
    string SubmissionGuidelines,
    IReadOnlyList<JudgingCriterion> Criteria,
    int SubmissionCount,
    bool IsFeatured = false
);

public class SubmissionItem
{
    public string Id { get; set; } = string.Empty;
    public string ChallengeId { get; set; } = string.Empty;
    public string ChallengeCode { get; set; } = string.Empty;
    public string ChallengeTitle { get; set; } = string.Empty;
    public string Title { get; set; } = string.Empty;
    public string AuthorHandle { get; set; } = string.Empty;
    public string Summary { get; set; } = string.Empty;
    public string Justification { get; set; } = string.Empty;
    public List<string> TechStack { get; set; } = new();
    public string RepoUrl { get; set; } = string.Empty;
    public int EstimatedMonthlyCloudBill { get; set; }
    public DateTime SubmittedAt { get; set; } = DateTime.Now;
    public SubmissionStatus Status { get; set; } = SubmissionStatus.PendingReview;
    public double PeerOverkillScore { get; set; }
    public int PeerVotesCount { get; set; }
    public string? AwardedMedal { get; set; }
}

public class SubmissionFormModel
{
    [Required(ErrorMessage = "Please select a challenge.")]
    public string ChallengeId { get; set; } = "hello-world-satellite";

    [Required(ErrorMessage = "Give your over-engineered creation an epic title.")]
    [StringLength(90, MinimumLength = 5, ErrorMessage = "Title must be between 5 and 90 characters.")]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "List at least one buzzword or technology.")]
    [StringLength(240, MinimumLength = 3, ErrorMessage = "Please list your tech stack (comma-separated).")]
    public string TechStackCsv { get; set; } = string.Empty;

    [Required(ErrorMessage = "Repository or demo link is required.")]
    [Url(ErrorMessage = "Please enter a valid URL (e.g. https://github.com/...).")]
    public string RepoUrl { get; set; } = string.Empty;

    [Range(0, 1000000, ErrorMessage = "Estimated monthly cloud bill must be between $0 and $1,000,000.")]
    public int EstimatedMonthlyCloudBill { get; set; } = 420;

    [Required(ErrorMessage = "Explain why this couldn't possibly be a 1-line solution.")]
    [StringLength(1200, MinimumLength = 20, ErrorMessage = "Justification must be at least 20 characters.")]
    public string Justification { get; set; } = string.Empty;
}

public class PeerScoreInput
{
    [Range(1, 100)]
    public int UnnecessaryComplexity { get; set; } = 90;

    [Range(1, 100)]
    public int ArchitecturalAbsurdity { get; set; } = 88;

    [Range(1, 100)]
    public int ActuallyWorks { get; set; } = 80;

    [Range(1, 100)]
    public int SatiricalPresentation { get; set; } = 85;

    public double WeightedScore =>
        Math.Round(
            UnnecessaryComplexity * 0.40 +
            ArchitecturalAbsurdity * 0.30 +
            ActuallyWorks * 0.20 +
            SatiricalPresentation * 0.10, 1);
}

public record LeaderboardEntry(
    int Rank,
    string Handle,
    string DisplayName,
    string SignatureSolution,
    int GoldMedals,
    int SilverMedals,
    int BronzeMedals,
    int AvgMonthlyCloudCost,
    double OverkillScore
);

public class ShameEntry
{
    public string Id { get; set; } = string.Empty;
    public string Badge { get; set; } = "CRIMINALLY SIMPLE";
    public string AuthorHandle { get; set; } = string.Empty;
    public string ChallengeCode { get; set; } = string.Empty;
    public string OffendingTitle { get; set; } = string.Empty;
    public string JudgeRoast { get; set; } = string.Empty;
    public int RespectsPaid { get; set; }
    public DateTime DisqualifiedAt { get; set; } = DateTime.Now;
}

public class UserProfileModel
{
    public string Handle { get; set; } = "@byte_alchemist";
    public string DisplayName { get; set; } = "Alex \"Overkill\" Rivera";
    public string Initials { get; set; } = "BA";
    public string Title { get; set; } = "Grandmaster of Unnecessary Abstraction";
    public string Bio { get; set; } = "Why write 3 lines of clean code when 14 Docker containers, a Kafka topic, and a custom Rust operator can accomplish the same thing in 1.8 seconds?";
    public int GlobalRank { get; set; } = 1;
    public int GoldMedals { get; set; } = 7;
    public int SilverMedals { get; set; } = 2;
    public int BronzeMedals { get; set; } = 1;
    public int ShameStrikes { get; set; } = 0;
    public List<string> EarnedBadges { get; set; } = new()
    {
        "7x GOLD MEDALIST",
        "CERTIFIED K8S ABUSER",
        "0 SIMPLICITY STRIKES",
        "CLOUD BILL CHAMPION"
    };
}

public class ProfileEditModel
{
    [Required(ErrorMessage = "Display name is required.")]
    [StringLength(50, MinimumLength = 2)]
    public string DisplayName { get; set; } = string.Empty;

    [Required(ErrorMessage = "Athlete title is required.")]
    [StringLength(70, MinimumLength = 4)]
    public string Title { get; set; } = string.Empty;

    [Required(ErrorMessage = "Bio is required.")]
    [StringLength(300, MinimumLength = 10)]
    public string Bio { get; set; } = string.Empty;
}
