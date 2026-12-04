using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>The team's membership policy and enforcement state.</summary>
    public class TeamAccessControlPolicy
    {
        /// <summary>The team's own policy, or null if none applies.</summary>
        [JsonPropertyName("policy")]
        public AccessControlPolicy? Policy { get; set; }

        /// <summary>Whether Mattermost enforces the policy for team membership.</summary>
        [JsonPropertyName("enforced")]
        public bool Enforced { get; set; }

        /// <summary>Visible parent policy summaries, when present.</summary>
        [JsonPropertyName("parent_policies")]
        public IReadOnlyList<AccessControlPolicy>? ParentPolicies { get; set; }
    }
}
