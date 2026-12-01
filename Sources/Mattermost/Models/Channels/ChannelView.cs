using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A view configured for a Mattermost channel.</summary>
    public class ChannelView
    {
        /// <summary>View identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Native view type, such as kanban.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>User who created the view.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>View title.</summary>
        [JsonPropertyName("title")]
        public string Title { get; set; } = string.Empty;

        /// <summary>View description.</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Position in the channel's view list.</summary>
        [JsonPropertyName("sort_order")]
        public long SortOrder { get; set; }

        /// <summary>Type-specific view properties.</summary>
        [JsonPropertyName("props")]
        public IDictionary<string, JsonElement>? Props { get; set; }

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero while active.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }
    }
}
