using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>A message queued for delivery by Mattermost.</summary>
    public class ScheduledPost
    {
        /// <summary>Scheduled post identifier assigned by the server.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds. Required when updating the scheduled post.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Legacy deletion time in Unix milliseconds.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Owner identifier assigned by the server. Required when updating the scheduled post.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Channel where the post will be sent.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Root post identifier for a reply, or empty for a top-level post.</summary>
        [JsonPropertyName("root_id")]
        public string RootId { get; set; } = string.Empty;

        /// <summary>Message text. May be empty when the post contains attachments.</summary>
        [JsonPropertyName("message")]
        public string Text { get; set; } = string.Empty;

        /// <summary>Native post type, or empty for a normal post.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Extensible post properties.</summary>
        [JsonPropertyName("props")]
        public IDictionary<string, object>? Props { get; set; }

        /// <summary>Identifiers of attached files.</summary>
        [JsonPropertyName("file_ids")]
        public IList<string>? FileIdentifiers { get; set; }

        /// <summary>Server-provided post metadata, including attachment information.</summary>
        [JsonPropertyName("metadata")]
        public IDictionary<string, object>? Metadata { get; set; }

        /// <summary>Native priority properties.</summary>
        [JsonPropertyName("priority")]
        public IDictionary<string, object>? Priority { get; set; }

        /// <summary>Scheduled delivery time in Unix milliseconds.</summary>
        [JsonPropertyName("scheduled_at")]
        public long ScheduledAt { get; set; }

        /// <summary>Time in Unix milliseconds when the server processed the schedule, or zero if pending.</summary>
        [JsonPropertyName("processed_at")]
        public long ProcessedAt { get; set; }

        /// <summary>Native delivery error code, or empty when there is no error.</summary>
        [JsonPropertyName("error_code")]
        public string ErrorCode { get; set; } = string.Empty;

        /// <summary>Use weekly for recurrence or an empty string to stop it. Null omits the field from writes.</summary>
        [JsonPropertyName("repeat_type")]
        public string? RepeatType { get; set; }

        /// <summary>IANA time zone required for weekly recurrence.</summary>
        [JsonPropertyName("repeat_timezone")]
        public string? RepeatTimezone { get; set; }
    }
}
