using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>The peer's response to a federation message.</summary>
    public class RemoteClusterMessageResponse
    {
        /// <summary>Native federation status, such as OK or FAIL.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Protocol-level error, independent of the HTTP status.</summary>
        [JsonPropertyName("err")]
        public string? Error { get; set; }

        /// <summary>Native topic-specific response, when present.</summary>
        [JsonPropertyName("payload")]
        public JsonElement? Payload { get; set; }
    }
}
