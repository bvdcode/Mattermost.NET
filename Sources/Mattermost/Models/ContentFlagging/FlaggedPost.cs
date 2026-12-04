using Mattermost.Models.Posts;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.ContentFlagging
{
    /// <summary>A flagged post as returned to a content reviewer.</summary>
    public class FlaggedPost : PostSnapshot
    {
        /// <summary>Native post metadata such as priority and attachments.</summary>
        [JsonPropertyName("metadata")]
        public JsonElement? Metadata { get; set; }
    }
}
