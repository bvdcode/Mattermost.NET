using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>Notification queue counts, not delivery receipts.</summary>
    public class ChannelAttributeNotifyResult
    {
        /// <summary>Administrators queued for notification.</summary>
        [JsonPropertyName("queued_admin_count")]
        public long QueuedAdminCount { get; set; }

        /// <summary>Channels covered by the queued notifications.</summary>
        [JsonPropertyName("queued_channel_count")]
        public long QueuedChannelCount { get; set; }

        /// <summary>Channels that have no administrator to notify.</summary>
        [JsonPropertyName("channels_without_admin_count")]
        public long ChannelsWithoutAdminCount { get; set; }

        /// <summary>Whether the server reached its batch limit before processing every assignment.</summary>
        [JsonPropertyName("truncated")]
        public bool Truncated { get; set; }
    }
}
