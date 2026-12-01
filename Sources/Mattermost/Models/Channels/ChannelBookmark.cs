using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A link, attachment or externally managed bookmark in a channel.</summary>
    public class ChannelBookmark
    {
        /// <summary>Bookmark identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero for an active bookmark.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Owner identifier.</summary>
        [JsonPropertyName("owner_id")]
        public string OwnerId { get; set; } = string.Empty;

        /// <summary>File identifier for a file bookmark.</summary>
        [JsonPropertyName("file_id")]
        public string FileId { get; set; } = string.Empty;

        /// <summary>Display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Position in the channel's bookmark list.</summary>
        [JsonPropertyName("sort_order")]
        public long SortOrder { get; set; }

        /// <summary>Destination URL for a link bookmark.</summary>
        [JsonPropertyName("link_url")]
        public string LinkUrl { get; set; } = string.Empty;

        /// <summary>Optional image URL for a link bookmark.</summary>
        [JsonPropertyName("image_url")]
        public string ImageUrl { get; set; } = string.Empty;

        /// <summary>Optional emoji name.</summary>
        [JsonPropertyName("emoji")]
        public string Emoji { get; set; } = string.Empty;

        /// <summary>Native type, such as link, file or board. The bookmarks API can create link and file bookmarks.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Target identifier for an externally managed bookmark.</summary>
        [JsonPropertyName("target_id")]
        public string TargetId { get; set; } = string.Empty;

        /// <summary>Original bookmark identifier, when present.</summary>
        [JsonPropertyName("original_id")]
        public string OriginalId { get; set; } = string.Empty;

        /// <summary>Parent bookmark identifier, when present.</summary>
        [JsonPropertyName("parent_id")]
        public string ParentId { get; set; } = string.Empty;

        /// <summary>Attached file details, when available to the caller.</summary>
        [JsonPropertyName("file")]
        public FileDetails? File { get; set; }
    }
}
