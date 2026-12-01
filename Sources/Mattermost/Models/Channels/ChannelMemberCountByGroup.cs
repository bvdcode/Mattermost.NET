using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>The number of a group's members in a channel.</summary>
    public class ChannelMemberCountByGroup
    {
        /// <summary>The Mattermost group ID.</summary>
        [JsonPropertyName("group_id")]
        public string GroupId { get; set; } = string.Empty;

        /// <summary>The number of group members in the channel.</summary>
        [JsonPropertyName("channel_member_count")]
        public long MemberCount { get; set; }

        /// <summary>The number of distinct time zones for these members when requested.</summary>
        [JsonPropertyName("channel_member_timezones_count")]
        public long MemberTimezonesCount { get; set; }
    }
}
