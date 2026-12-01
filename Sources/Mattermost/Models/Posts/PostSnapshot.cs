using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>Common post fields returned by channel views and compliance reports.</summary>
    public abstract class PostSnapshot
    {
        /// <summary>Post identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Last edit time in Unix milliseconds.</summary>
        [JsonPropertyName("edit_at")]
        public long EditedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero if not deleted.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Whether the post is pinned.</summary>
        [JsonPropertyName("is_pinned")]
        public bool IsPinned { get; set; }

        /// <summary>Whether the post has reactions.</summary>
        [JsonPropertyName("has_reactions")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingDefault)]
        public bool HasReactions { get; set; }

        /// <summary>Author identifier.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Identifier of the thread root, if this post is a reply.</summary>
        [JsonPropertyName("root_id")]
        public string? RootId { get; set; }

        /// <summary>Identifier of the original post, if present.</summary>
        [JsonPropertyName("original_id")]
        public string? OriginalId { get; set; }

        /// <summary>Post text.</summary>
        [JsonPropertyName("message")]
        public string? Text { get; set; }

        /// <summary>Native post type.</summary>
        [JsonPropertyName("type")]
        public string? Type { get; set; }

        /// <summary>Post hashtags.</summary>
        [JsonPropertyName("hashtags")]
        public string? Hashtags { get; set; }

        /// <summary>Client-supplied identifier of the pending post, if present.</summary>
        [JsonPropertyName("pending_post_id")]
        public string? PendingPostId { get; set; }

        /// <summary>Number of thread replies.</summary>
        [JsonPropertyName("reply_count")]
        public int ReplyCount { get; set; }

        /// <summary>Last thread reply time in Unix milliseconds.</summary>
        [JsonPropertyName("last_reply_at")]
        public long LastReplyAt { get; set; }

        /// <summary>Identifiers of attached files.</summary>
        [JsonPropertyName("file_ids")]
        public IList<string> FileIdentifiers { get; set; } = new List<string>();

        /// <summary>Native post properties, including integration data.</summary>
        [JsonPropertyName("props")]
        public IDictionary<string, JsonElement> RawProps { get; set; } = new Dictionary<string, JsonElement>();

        /// <summary>Typed post properties, such as file attachments and links.</summary>
        [JsonIgnore]
        public PostProps Props => JsonSerializer.SerializeToElement(RawProps).Deserialize<PostProps>() ?? new PostProps();

        /// <summary>Whether the post is a thread root.</summary>
        [JsonIgnore]
        public bool IsRoot => string.IsNullOrWhiteSpace(RootId);
    }
}
