using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>A user's acknowledgement of a post.</summary>
    public class PostAcknowledgement
    {
        /// <summary>Identifier of the acknowledging user.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Identifier of the acknowledged post.</summary>
        [JsonPropertyName("post_id")]
        public string PostId { get; set; } = string.Empty;

        /// <summary>Acknowledgement time in Unix milliseconds.</summary>
        [JsonPropertyName("acknowledged_at")]
        public long AcknowledgedAt { get; set; }

        /// <summary>Identifier of the post's channel.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Identifier of the remote cluster, when present.</summary>
        [JsonPropertyName("remote_id")]
        public string? RemoteId { get; set; }
    }
}
