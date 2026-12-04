using Mattermost.Enums;
using Mattermost.Models.ContentFlagging;
using Mattermost.Models.PropertySystem;
using Mattermost.Models.Users;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Content flagging, review, and reporting operations on Enterprise Advanced servers.</summary>
    public interface IMattermostContentFlaggingClient
    {
        /// <summary>Get the system-wide content flagging configuration. Requires Manage System permission.</summary>
        Task<ContentFlaggingConfig> GetContentFlaggingConfigAsync(CancellationToken cancellationToken = default);

        /// <summary>Replace the system-wide content flagging configuration. Read it first to preserve the existing settings.</summary>
        Task UpdateContentFlaggingConfigAsync(ContentFlaggingConfig config, CancellationToken cancellationToken = default);

        /// <summary>Get filing options. Pass a team identifier to include reporter notification settings, as a reviewer of that team.</summary>
        Task<ContentFlaggingReportingOptions> GetContentFlaggingReportingOptionsAsync(string? teamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Check whether content flagging is enabled for the specified team.</summary>
        Task<bool> GetTeamContentFlaggingEnabledAsync(string teamId, CancellationToken cancellationToken = default);

        /// <summary>Flag a post using one of the configured reasons.</summary>
        Task FlagPostAsync(string postId, string reason, string? comment = null, CancellationToken cancellationToken = default);

        /// <summary>Get content flagging property field definitions keyed by their native names.</summary>
        Task<IReadOnlyDictionary<string, PropertyField>> GetContentFlaggingFieldsAsync(CancellationToken cancellationToken = default);

        /// <summary>Get a flagged post's property values. Requires a reviewer of the post's team.</summary>
        Task<IReadOnlyList<PropertyValue>> GetFlaggedPostFieldValuesAsync(string postId, CancellationToken cancellationToken = default);

        /// <summary>Get the post under review, including its flagged content. Requires a reviewer of the post's team.</summary>
        Task<FlaggedPost> GetFlaggedPostAsync(string postId, CancellationToken cancellationToken = default);

        /// <summary>Search the team's eligible reviewers. Requires a reviewer of that team.</summary>
        Task<IReadOnlyList<User>> SearchContentReviewersAsync(string teamId, string? term = null,
            CancellationToken cancellationToken = default);

        /// <summary>Assign a flagged post to an eligible reviewer of the post's team.</summary>
        Task AssignFlaggedPostReviewerAsync(string postId, string reviewerId, CancellationToken cancellationToken = default);

        /// <summary>Resolve a report by retaining the post. Requires a reviewer of the post's team.</summary>
        Task KeepFlaggedPostAsync(string postId, string? comment = null, CancellationToken cancellationToken = default);

        /// <summary>Resolve a report by permanently removing the post. Requires a reviewer of the post's team.</summary>
        Task RemoveFlaggedPostAsync(string postId, string? comment = null, CancellationToken cancellationToken = default);

        /// <summary>Generate and download the flagged post report ZIP archive. Requires a reviewer of the post's team.</summary>
        Task<byte[]> DownloadFlaggedPostReportAsync(string postId, string? comment = null, FlaggedPostReviewAction? plannedAction = null,
            CancellationToken cancellationToken = default);

        /// <summary>Generate and download the post exposure report as UTF-8 CSV. Requires a reviewer of the post's team.</summary>
        Task<byte[]> DownloadFlaggedPostExposureReportAsync(string postId, CancellationToken cancellationToken = default);
    }
}
