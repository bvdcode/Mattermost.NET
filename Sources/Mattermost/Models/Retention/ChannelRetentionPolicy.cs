using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>Retention duration for a channel accessible to a user.</summary>
    public class ChannelRetentionPolicy
    {
        /// <summary>Channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Number of days to retain posts. A negative value is indefinite.</summary>
        [JsonPropertyName("post_duration")]
        public long PostDurationDays { get; set; }
    }
}
