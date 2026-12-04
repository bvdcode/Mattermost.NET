using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>A message from the native Mattermost federation protocol.</summary>
    public class RemoteClusterMessage
    {
        /// <summary>The native unique message identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>The receiver's protocol topic.</summary>
        [JsonPropertyName("topic")]
        public string Topic { get; set; } = string.Empty;

        /// <summary>Message creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Native topic-specific JSON payload.</summary>
        [JsonPropertyName("payload")]
        public JsonElement Payload { get; set; }
    }
}
