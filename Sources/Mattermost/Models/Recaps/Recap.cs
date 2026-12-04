using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>A channel recap and its generation state.</summary>
    public class Recap
    {
        /// <summary>Recap identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Identifier of the user who owns the recap.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Recap title.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero if not deleted.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Time this recap was marked as read, in Unix milliseconds, or zero if unread.</summary>
        [JsonPropertyName("read_at")]
        public long ReadAt { get; set; }

        /// <summary>Time this recap was marked as viewed, in Unix milliseconds, or zero if unviewed.</summary>
        [JsonPropertyName("viewed_at")]
        public long ViewedAt { get; set; }

        /// <summary>Total number of messages considered for the recap.</summary>
        [JsonPropertyName("total_message_count")]
        public int TotalMessageCount { get; set; }

        /// <summary>Native generation status, such as pending, processing, completed, failed, or skipped.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Identifier of the agent's bot account.</summary>
        [JsonPropertyName("bot_id")]
        public string BotId { get; set; } = string.Empty;

        /// <summary>Identifier of the schedule that generated this recap, if any.</summary>
        [JsonPropertyName("scheduled_recap_id")]
        public string? ScheduledRecapId { get; set; }

        /// <summary>Native reason code when generation was skipped.</summary>
        [JsonPropertyName("skip_reason")]
        public string? SkipReason { get; set; }

        /// <summary>Per-channel results, when included by the server.</summary>
        [JsonPropertyName("channels")]
        public IReadOnlyList<RecapChannel>? Channels { get; set; }
    }
}
