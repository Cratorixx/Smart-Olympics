using SmartOlympics.Models;

namespace SmartOlympics.Services;

public interface ISmartOlympicsService
{
    Task<IReadOnlyList<TelemetryMetric>> GetTelemetryMetricsAsync();
    Task<IReadOnlyList<AnnouncementItem>> GetAnnouncementsAsync();
    Task<IReadOnlyList<ChallengeItem>> GetChallengesAsync(ChallengeCategory category = ChallengeCategory.All, string? search = null);
    Task<IReadOnlyList<ChallengeItem>> GetFeaturedChallengesAsync();
    Task<ChallengeItem?> GetChallengeByIdAsync(string id);

    Task<IReadOnlyList<SubmissionItem>> GetJudgingQueueAsync();
    Task<SubmissionItem> SubmitSolutionAsync(SubmissionFormModel form);
    Task<bool> ScoreSubmissionAsync(string submissionId, PeerScoreInput score);
    Task<ShameEntry?> FlagTooSimpleAsync(string submissionId, string? customRoast = null);
    Task<bool> DeleteSubmissionAsync(string submissionId);

    Task<IReadOnlyList<LeaderboardEntry>> GetLeaderboardAsync();
    Task<IReadOnlyList<ShameEntry>> GetHallOfShameAsync();
    Task<int> PayRespectsAsync(string shameId);

    Task<UserProfileModel> GetUserProfileAsync();
    Task<IReadOnlyList<SubmissionItem>> GetUserSubmissionsAsync();
    Task<UserProfileModel> UpdateUserProfileAsync(ProfileEditModel edit);
}
