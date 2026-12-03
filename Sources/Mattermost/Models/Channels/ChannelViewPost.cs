using Mattermost.Models.Posts;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A post from a channel view, including any requested property metadata.</summary>
    public class ChannelViewPost : PostSnapshot
    {
        /// <summary>Native post metadata, including optional view properties.</summary>
        [JsonPropertyName("metadata")]
        public ChannelViewPostMetadata? Metadata { get; set; }
    }
}
