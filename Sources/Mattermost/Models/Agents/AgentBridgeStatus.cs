using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>Availability of the server's agents bridge.</summary>
    public class AgentBridgeStatus
    {
        /// <summary>Whether the agents bridge is available.</summary>
        [JsonPropertyName("available")]
        public bool Available { get; set; }

        /// <summary>Native reason code when the bridge is unavailable.</summary>
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }
}
