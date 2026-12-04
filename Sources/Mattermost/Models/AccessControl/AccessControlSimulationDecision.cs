using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A simulated decision for one action.</summary>
    public class AccessControlSimulationDecision
    {
        /// <summary>Whether the simulated action is allowed.</summary>
        [JsonPropertyName("decision")]
        public bool Allowed { get; set; }

        /// <summary>Contributing rules and reasons, in server order.</summary>
        [JsonPropertyName("blame")]
        public IReadOnlyList<AccessControlSimulationContribution>? Contributions { get; set; }
    }
}
