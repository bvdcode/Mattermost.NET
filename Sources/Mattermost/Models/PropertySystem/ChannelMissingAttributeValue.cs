using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A channel without a value for a system-level channel attribute.</summary>
    public class ChannelMissingAttributeValue
    {
        /// <summary>Channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Channel URL name.</summary>
        [JsonPropertyName("channel_name")]
        public string ChannelName { get; set; } = string.Empty;

        /// <summary>Display name of the channel.</summary>
        [JsonPropertyName("channel_display_name")]
        public string ChannelDisplayName { get; set; } = string.Empty;

        /// <summary>Native channel type.</summary>
        [JsonPropertyName("channel_type")]
        public string ChannelType { get; set; } = string.Empty;

        /// <summary>Team identifier.</summary>
        [JsonPropertyName("team_id")]
        public string TeamId { get; set; } = string.Empty;

        /// <summary>Display name of the team.</summary>
        [JsonPropertyName("team_display_name")]
        public string TeamDisplayName { get; set; } = string.Empty;

        /// <summary>Shared channels are not local and do not block making the attribute required.</summary>
        [JsonPropertyName("is_local")]
        public bool IsLocal { get; set; }

        /// <summary>Administrators of this channel.</summary>
        [JsonPropertyName("channel_admins")]
        public IList<ChannelAttributeAdmin> ChannelAdmins { get; set; } = new List<ChannelAttributeAdmin>();
    }
}
