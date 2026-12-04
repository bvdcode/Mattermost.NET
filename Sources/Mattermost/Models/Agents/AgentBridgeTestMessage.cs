using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>A message captured in a test bridge request.</summary>
    public class AgentBridgeTestMessage
    {
        /// <summary>Native message role.</summary>
        [JsonPropertyName("role")]
        public string Role { get; set; } = string.Empty;

        /// <summary>Message text.</summary>
        [JsonPropertyName("message")]
        public string Text { get; set; } = string.Empty;

        /// <summary>Attached file identifiers, when present.</summary>
        [JsonPropertyName("file_ids")]
        public IReadOnlyList<string>? FileIds { get; set; }
    }
}
