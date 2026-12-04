using System.Collections.Generic;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>Global and per-team reviewer selection rules.</summary>
    public class ContentFlaggingReviewerSettings
    {
        /// <summary>Whether teams share a common pool of reviewers.</summary>
        public bool? CommonReviewers { get; set; }

        /// <summary>Whether system administrators may review flagged posts.</summary>
        public bool? SystemAdminsAsReviewers { get; set; }

        /// <summary>Whether team administrators may review flagged posts in their team.</summary>
        public bool? TeamAdminsAsReviewers { get; set; }

        /// <summary>User identifiers of the common reviewers.</summary>
        public IReadOnlyList<string>? CommonReviewerIds { get; set; }

        /// <summary>Per-team overrides, keyed by team identifier.</summary>
        public Dictionary<string, ContentFlaggingTeamReviewers>? TeamReviewersSetting { get; set; }
    }
}
