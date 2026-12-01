using Mattermost.Models.Channels;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Responses
{
    /// <summary>An ordered page of posts returned for a channel view.</summary>
    public class ChannelViewPostsResponse
    {
        /// <summary>Post identifiers in server order.</summary>
        [JsonPropertyName("order")]
        public IReadOnlyList<string> Order { get; set; } = new List<string>();

        /// <summary>Post entries keyed by identifier.</summary>
        [JsonPropertyName("posts")]
        public IReadOnlyDictionary<string, ChannelViewPost> Posts { get; set; } = new Dictionary<string, ChannelViewPost>();

        /// <summary>Identifier of the next post, if returned.</summary>
        [JsonPropertyName("next_post_id")]
        public string? NextPostId { get; set; }

        /// <summary>Identifier of the previous post, if returned.</summary>
        [JsonPropertyName("prev_post_id")]
        public string? PreviousPostId { get; set; }

        /// <summary>Whether another page is available.</summary>
        [JsonPropertyName("has_next")]
        public bool HasNext { get; set; }
    }
}
