using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A channel permission and its moderation settings.</summary>
    public class ChannelModeration
    {
        /// <summary>The native Mattermost permission name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>The permissions for members and guests.</summary>
        [JsonPropertyName("roles")]
        public ChannelModerationRoles? Roles { get; set; }
    }
}
