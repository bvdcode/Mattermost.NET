using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>Editable bookmark fields. Null properties are omitted.</summary>
    public class ChannelBookmarkPatch
    {
        /// <summary>New file identifier.</summary>
        [JsonPropertyName("file_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? FileId { get; set; }

        /// <summary>New display name.</summary>
        [JsonPropertyName("display_name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? DisplayName { get; set; }

        /// <summary>New sort position. Use the reorder operation to also shift other bookmarks.</summary>
        [JsonPropertyName("sort_order")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public long? SortOrder { get; set; }

        /// <summary>New destination URL.</summary>
        [JsonPropertyName("link_url")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? LinkUrl { get; set; }

        /// <summary>New image URL, or empty to clear it.</summary>
        [JsonPropertyName("image_url")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ImageUrl { get; set; }

        /// <summary>New emoji name, or empty to clear it.</summary>
        [JsonPropertyName("emoji")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Emoji { get; set; }
    }
}
