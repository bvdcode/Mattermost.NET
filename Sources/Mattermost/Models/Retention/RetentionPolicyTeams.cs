using Mattermost.Models.Teams;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>A page of teams assigned to a retention policy.</summary>
    public class RetentionPolicyTeams
    {
        /// <summary>Teams in the requested page.</summary>
        [JsonPropertyName("teams")]
        public IList<Team> Teams { get; set; } = new List<Team>();

        /// <summary>Total assigned teams.</summary>
        [JsonPropertyName("total_count")]
        public long TotalCount { get; set; }
    }
}
