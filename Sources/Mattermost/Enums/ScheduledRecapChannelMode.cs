using System.Text.Json.Serialization;

namespace Mattermost.Enums
{
    /// <summary>How a scheduled recap selects channels.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<ScheduledRecapChannelMode>))]
    public enum ScheduledRecapChannelMode
    {
        /// <summary>Include the explicitly selected channels.</summary>
        [JsonStringEnumMemberName("specific")]
        Specific,

        /// <summary>Include channels where the user has unread messages.</summary>
        [JsonStringEnumMemberName("all_unreads")]
        AllUnreads
    }
}
