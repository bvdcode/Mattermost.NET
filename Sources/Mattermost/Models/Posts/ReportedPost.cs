using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>A post returned by a compliance reporting query.</summary>
    public class ReportedPost : PostSnapshot
    {
        /// <summary>Native report metadata, when requested and available.</summary>
        [JsonPropertyName("metadata")]
        public JsonElement? Metadata { get; set; }

        /// <summary>Additional properties included by the server.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? AdditionalData { get; set; }
    }
}
