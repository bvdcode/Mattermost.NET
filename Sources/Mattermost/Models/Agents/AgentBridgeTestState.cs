using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>Current bridge fixture configuration and recorded requests.</summary>
    public class AgentBridgeTestState : AgentBridgeTestConfiguration
    {
        /// <summary>Requests captured by the test bridge, when recording is enabled.</summary>
        [JsonPropertyName("recorded_requests")]
        public IReadOnlyList<AgentBridgeTestRequest>? RecordedRequests { get; set; }
    }
}
