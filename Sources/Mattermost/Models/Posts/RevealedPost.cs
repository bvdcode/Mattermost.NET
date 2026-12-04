using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>A burn-on-read post revealed to the signed-in recipient.</summary>
    public class RevealedPost : PostSnapshot
    {
        /// <summary>Native post metadata, when provided.</summary>
        [JsonPropertyName("metadata")]
        public JsonElement? Metadata { get; set; }
    }
}
