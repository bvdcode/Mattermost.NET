using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>Available reporting and reviewing options for content flagging.</summary>
    public class ContentFlaggingReportingOptions
    {
        /// <summary>Reasons available when flagging a post.</summary>
        [JsonPropertyName("reasons")]
        public IReadOnlyList<string> Reasons { get; set; } = Array.Empty<string>();

        /// <summary>Whether the reporter must supply a comment.</summary>
        [JsonPropertyName("reporter_comment_required")]
        public bool ReporterCommentRequired { get; set; }

        /// <summary>Whether the reviewer must supply a decision comment.</summary>
        [JsonPropertyName("reviewer_comment_required")]
        public bool ReviewerCommentRequired { get; set; }

        /// <summary>Whether the reporter is notified when a post is retained. Available to reviewers.</summary>
        [JsonPropertyName("notify_reporter_on_dismissal")]
        public bool? NotifyReporterOnDismissal { get; set; }

        /// <summary>Whether the reporter is notified when a post is removed. Available to reviewers.</summary>
        [JsonPropertyName("notify_reporter_on_removal")]
        public bool? NotifyReporterOnRemoval { get; set; }
    }
}
