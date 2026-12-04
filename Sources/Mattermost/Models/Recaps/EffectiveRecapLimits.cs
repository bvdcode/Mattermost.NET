using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>Effective recap limits. A negative one disables a limit.</summary>
    public class EffectiveRecapLimits
    {
        /// <summary>Maximum recaps per day.</summary>
        [JsonPropertyName("max_recaps_per_day")]
        public int MaxRecapsPerDay { get; set; }

        /// <summary>Maximum saved recap schedules.</summary>
        [JsonPropertyName("max_scheduled_recaps")]
        public int MaxScheduledRecaps { get; set; }

        /// <summary>Maximum channels per recap.</summary>
        [JsonPropertyName("max_channels_per_recap")]
        public int MaxChannelsPerRecap { get; set; }

        /// <summary>Maximum source posts per recap.</summary>
        [JsonPropertyName("max_posts_per_recap")]
        public int MaxPostsPerRecap { get; set; }

        /// <summary>Maximum source tokens per recap.</summary>
        [JsonPropertyName("max_tokens_per_recap")]
        public int MaxTokensPerRecap { get; set; }

        /// <summary>Maximum source posts processed per day.</summary>
        [JsonPropertyName("max_posts_per_day")]
        public int MaxPostsPerDay { get; set; }

        /// <summary>Minimum delay between recap requests, in minutes.</summary>
        [JsonPropertyName("cooldown_minutes")]
        public int CooldownMinutes { get; set; }

        /// <summary>Native limit source, such as system, group, or user.</summary>
        [JsonPropertyName("source")]
        public string Source { get; set; } = string.Empty;

        /// <summary>Identifier of the group or user that supplies an override.</summary>
        [JsonPropertyName("source_id")]
        public string SourceId { get; set; } = string.Empty;
    }
}
