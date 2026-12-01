using Mattermost.Models.Channels;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Responses
{
    /// <summary>The updated bookmark and, when replaced, its previous bookmark record.</summary>
    public class UpdateChannelBookmarkResponse
    {
        /// <summary>Updated bookmark, when returned.</summary>
        [JsonPropertyName("updated")]
        public ChannelBookmark? Updated { get; set; }

        /// <summary>Previous bookmark, when the update replaced it.</summary>
        [JsonPropertyName("deleted")]
        public ChannelBookmark? Deleted { get; set; }
    }
}
