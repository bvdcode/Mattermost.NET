using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>Fixture data for the server's end-to-end agent bridge.</summary>
    public class AgentBridgeTestConfiguration
    {
        /// <summary>Availability reported by the test bridge.</summary>
        [JsonPropertyName("status")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AgentBridgeStatus? Status { get; set; }

        /// <summary>Agents returned by the test bridge.</summary>
        [JsonPropertyName("agents")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<MattermostAgent>? Agents { get; set; }

        /// <summary>Services returned by the test bridge.</summary>
        [JsonPropertyName("services")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyList<AgentService>? Services { get; set; }

        /// <summary>Queued responses keyed by native operation names, such as recap_summary.</summary>
        [JsonPropertyName("agent_completions")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, IReadOnlyList<AgentBridgeTestCompletion>>? AgentCompletions { get; set; }

        /// <summary>Optional feature flag changes made when configuring the test bridge.</summary>
        [JsonPropertyName("feature_flags")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public AgentBridgeTestFeatureFlags? FeatureFlags { get; set; }

        /// <summary>Whether the bridge should capture requests for inspection.</summary>
        [JsonPropertyName("record_requests")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? RecordRequests { get; set; }
    }
}
