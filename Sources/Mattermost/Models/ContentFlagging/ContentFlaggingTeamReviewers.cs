using System.Collections.Generic;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>Content flagging settings for one team.</summary>
    public class ContentFlaggingTeamReviewers
    {
        /// <summary>Whether flagging is enabled in the team.</summary>
        public bool? Enabled { get; set; }

        /// <summary>User identifiers of the team's reviewers.</summary>
        public IReadOnlyList<string>? ReviewerIds { get; set; }
    }
}
