using System.Text.Json.Serialization;

namespace Mattermost.Models
{
    /// <summary>Acknowledgement of a push notification received by a client device.</summary>
    public class PushNotificationAcknowledgement
    {
        /// <summary>The acknowledgement identifier from the push notification.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Client receipt time in Unix milliseconds.</summary>
        [JsonPropertyName("received_at")]
        public long ReceivedAt { get; set; }

        /// <summary>Client platform, such as ios or android.</summary>
        [JsonPropertyName("platform")]
        public string Platform { get; set; } = string.Empty;

        /// <summary>Native notification type from the received push notification.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Post identifier, when supplied by an ID-loaded message notification.</summary>
        [JsonPropertyName("post_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PostId { get; set; }

        /// <summary>Whether the notification uses the ID-loaded format.</summary>
        [JsonPropertyName("is_id_loaded")]
        public bool IsIdLoaded { get; set; }
    }
}
