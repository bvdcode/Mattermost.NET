using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>Highlights and action items from one channel in a recap.</summary>
    public class RecapChannel
    {
        /// <summary>Identifier of this channel result.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Identifier of the recap owning the result.</summary>
        [JsonPropertyName("recap_id")]
        public string RecapId { get; set; } = string.Empty;

        /// <summary>Identifier of the summarized channel.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>Name of the summarized channel.</summary>
        [JsonPropertyName("channel_name")]
        public string ChannelName { get; set; } = string.Empty;

        /// <summary>Highlights from the source messages.</summary>
        [JsonPropertyName("highlights")]
        public IReadOnlyList<string>? Highlights { get; set; }

        /// <summary>Action items from the source messages.</summary>
        [JsonPropertyName("action_items")]
        public IReadOnlyList<string>? ActionItems { get; set; }

        /// <summary>Identifiers of the posts included in the result.</summary>
        [JsonPropertyName("source_post_ids")]
        public IReadOnlyList<string>? SourcePostIds { get; set; }

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }
    }
}
