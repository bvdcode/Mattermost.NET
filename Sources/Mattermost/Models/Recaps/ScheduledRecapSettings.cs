using Mattermost.Enums;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>Writable settings for a recap schedule.</summary>
    public class ScheduledRecapSettings
    {
        /// <summary>Title of the generated recaps.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Days of the week on which the schedule may run.</summary>
        [JsonPropertyName("days_of_week")]
        public RecapScheduleDays DaysOfWeek { get; set; }

        /// <summary>Local time of day in 24-hour HH:mm format.</summary>
        [JsonPropertyName("time_of_day")]
        public string TimeOfDay { get; set; } = string.Empty;

        /// <summary>IANA time zone for the configured time of day.</summary>
        [JsonPropertyName("timezone")]
        public string TimeZone { get; set; } = string.Empty;

        /// <summary>The window of messages to include.</summary>
        [JsonPropertyName("time_period")]
        public RecapTimePeriod TimePeriod { get; set; }

        /// <summary>How channels are selected.</summary>
        [JsonPropertyName("channel_mode")]
        public ScheduledRecapChannelMode ChannelMode { get; set; }

        /// <summary>Channel identifiers. Required when selecting specific channels.</summary>
        [JsonPropertyName("channel_ids")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyCollection<string>? ChannelIds { get; set; }

        /// <summary>Optional instructions to pass to the selected agent.</summary>
        [JsonPropertyName("custom_instructions")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CustomInstructions { get; set; }

        /// <summary>Identifier of the agent that generates the recap.</summary>
        [JsonPropertyName("agent_id")]
        public string AgentId { get; set; } = string.Empty;

        /// <summary>Whether the schedule repeats after its next run.</summary>
        [JsonPropertyName("is_recurring")]
        public bool IsRecurring { get; set; }
    }
}
