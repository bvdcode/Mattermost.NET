using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>A granular retention policy and its assignment counts.</summary>
    public class RetentionPolicy
    {
        /// <summary>Policy identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Policy display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Number of days to retain posts. A negative value is indefinite.</summary>
        [JsonPropertyName("post_duration")]
        public long? PostDurationDays { get; set; }

        /// <summary>Number of assigned teams.</summary>
        [JsonPropertyName("team_count")]
        public long TeamCount { get; set; }

        /// <summary>Number of assigned channels.</summary>
        [JsonPropertyName("channel_count")]
        public long ChannelCount { get; set; }
    }
}
