using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Matching access control policies and their total count.</summary>
    public class AccessControlPolicyPage
    {
        /// <summary>Policies in the returned page.</summary>
        [JsonPropertyName("policies")]
        public IReadOnlyList<AccessControlPolicy>? Policies { get; set; }

        /// <summary>Number of all matching policies.</summary>
        [JsonPropertyName("total")]
        public long Total { get; set; }
    }
}
