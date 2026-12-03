using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>Moderation settings for the built-in channel roles.</summary>
    public class ChannelModerationRoles
    {
        /// <summary>The setting for channel guests.</summary>
        [JsonPropertyName("guests")]
        public ChannelModerationRole? Guests { get; set; }

        /// <summary>The setting for regular channel members.</summary>
        [JsonPropertyName("members")]
        public ChannelModerationRole? Members { get; set; }
    }
}
