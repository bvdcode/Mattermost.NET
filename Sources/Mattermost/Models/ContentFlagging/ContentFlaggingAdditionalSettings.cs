using System.Collections.Generic;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>Filing and review settings for content flagging.</summary>
    public class ContentFlaggingAdditionalSettings
    {
        /// <summary>Reasons users may select when flagging a post.</summary>
        public IReadOnlyList<string>? Reasons { get; set; }

        /// <summary>Whether the reporter must provide a comment.</summary>
        public bool? ReporterCommentRequired { get; set; }

        /// <summary>Whether the reviewer must provide a comment for decisions.</summary>
        public bool? ReviewerCommentRequired { get; set; }

        /// <summary>Whether to hide flagged content from regular users during review.</summary>
        public bool? HideFlaggedContent { get; set; }
    }
}
