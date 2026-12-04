using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>Feature flags that the agent bridge test facility can set.</summary>
    public class AgentBridgeTestFeatureFlags
    {
        /// <summary>Whether the agent bridge feature is enabled. Null leaves the flag unchanged in a configuration request.</summary>
        [JsonPropertyName("enable_ai_plugin_bridge")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? EnableAgentBridge { get; set; }

        /// <summary>Whether recaps are enabled. Null leaves the flag unchanged in a configuration request.</summary>
        [JsonPropertyName("enable_ai_recaps")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public bool? EnableRecaps { get; set; }
    }
}
