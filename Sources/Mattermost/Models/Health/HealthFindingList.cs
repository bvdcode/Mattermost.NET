using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Health
{
    /// <summary>The latest evaluation time and the findings matching the requested mute filter.</summary>
    public class HealthFindingList
    {
        /// <summary>Latest server evaluation time in Unix milliseconds, or zero if no findings have been evaluated.</summary>
        [JsonPropertyName("evaluated_at")]
        public long EvaluatedAt { get; set; }

        /// <summary>Matching findings.</summary>
        [JsonPropertyName("findings")]
        public IList<HealthFinding> Findings { get; set; } = new List<HealthFinding>();
    }
}
