using System.Collections.Generic;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>Notification rules for content flagging events.</summary>
    public class ContentFlaggingNotificationSettings
    {
        /// <summary>Targets for each event: flagged, assigned, removed, or dismissed. Targets are reviewers, author, or reporter.</summary>
        public Dictionary<string, IReadOnlyList<string>>? EventTargetMapping { get; set; }
    }
}
