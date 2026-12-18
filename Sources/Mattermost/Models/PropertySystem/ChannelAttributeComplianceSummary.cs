using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>Impact of making a channel attribute required.</summary>
    public class ChannelAttributeComplianceSummary
    {
        /// <summary>Absent when previewing a new attribute.</summary>
        [JsonPropertyName("field_id")]
        public string? FieldId { get; set; }

        /// <summary>Whether this attribute is currently required.</summary>
        [JsonPropertyName("required")]
        public bool Required { get; set; }

        /// <summary>Number of channels missing a value.</summary>
        [JsonPropertyName("missing_channel_count")]
        public long MissingChannelCount { get; set; }

        /// <summary>Number of shared channels.</summary>
        [JsonPropertyName("shared_channel_count")]
        public long SharedChannelCount { get; set; }

        /// <summary>Distinct administrators of affected channels.</summary>
        [JsonPropertyName("unique_admin_count")]
        public long UniqueAdminCount { get; set; }

        /// <summary>Affected channels without an administrator.</summary>
        [JsonPropertyName("channels_without_admin_count")]
        public long ChannelsWithoutAdminCount { get; set; }

        /// <summary>Localized notification text prepared by the server.</summary>
        [JsonPropertyName("message_preview")]
        public string MessagePreview { get; set; } = string.Empty;

        /// <summary>Time until the next notification can be queued, or zero when available.</summary>
        [JsonPropertyName("notify_cooldown_ms")]
        public long NotifyCooldownMilliseconds { get; set; }
    }
}
