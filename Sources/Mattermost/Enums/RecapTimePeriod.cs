using System.Text.Json.Serialization;

namespace Mattermost.Enums
{
    /// <summary>Time range covered by each recap run.</summary>
    [JsonConverter(typeof(JsonStringEnumConverter<RecapTimePeriod>))]
    public enum RecapTimePeriod
    {
        /// <summary>Messages from the last 24 hours.</summary>
        [JsonStringEnumMemberName("last_24h")]
        Last24Hours,

        /// <summary>Messages from the last week.</summary>
        [JsonStringEnumMemberName("last_week")]
        LastWeek,

        /// <summary>Messages since the user last read the channel.</summary>
        [JsonStringEnumMemberName("since_last_read")]
        SinceLastRead
    }
}
