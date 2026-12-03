using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A permission's value and whether it can be changed for one channel role.</summary>
    public class ChannelModerationRole
    {
        /// <summary>Whether the role has the permission.</summary>
        [JsonPropertyName("value")]
        public bool Value { get; set; }

        /// <summary>Whether the permission setting is enabled for moderation.</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }
    }
}
