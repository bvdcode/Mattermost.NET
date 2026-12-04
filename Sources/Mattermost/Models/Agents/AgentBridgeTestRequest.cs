using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>A completion request captured by the end-to-end agent bridge fixture.</summary>
    public class AgentBridgeTestRequest
    {
        /// <summary>Native operation name.</summary>
        [JsonPropertyName("operation")]
        public string Operation { get; set; } = string.Empty;

        /// <summary>Operation name supplied by the caller, when present.</summary>
        [JsonPropertyName("client_operation")]
        public string? ClientOperation { get; set; }

        /// <summary>More specific native operation name, when present.</summary>
        [JsonPropertyName("operation_sub_type")]
        public string? OperationSubType { get; set; }

        /// <summary>Identifier of the signed-in user that initiated the request.</summary>
        [JsonPropertyName("session_user_id")]
        public string? SessionUserId { get; set; }

        /// <summary>Identifier of the user the request was made for.</summary>
        [JsonPropertyName("user_id")]
        public string? UserId { get; set; }

        /// <summary>Channel identifier, when present.</summary>
        [JsonPropertyName("channel_id")]
        public string? ChannelId { get; set; }

        /// <summary>Agent identifier, when present.</summary>
        [JsonPropertyName("agent_id")]
        public string? AgentId { get; set; }

        /// <summary>Service identifier, when present.</summary>
        [JsonPropertyName("service_id")]
        public string? ServiceId { get; set; }

        /// <summary>Messages sent to the fixture.</summary>
        [JsonPropertyName("messages")]
        public IReadOnlyList<AgentBridgeTestMessage>? Messages { get; set; }

        /// <summary>Native structured response format, when present.</summary>
        [JsonPropertyName("json_output_format")]
        public JsonElement? JsonOutputFormat { get; set; }
    }
}
