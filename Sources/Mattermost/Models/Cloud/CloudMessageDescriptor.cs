using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>A localized message descriptor returned by Cloud.</summary>
    public class CloudMessageDescriptor
    {
        /// <summary>Translation identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Default message text.</summary>
        [JsonPropertyName("defaultMessage")]
        public string DefaultMessage { get; set; } = string.Empty;

        /// <summary>Interpolation values supplied by Cloud.</summary>
        [JsonPropertyName("values")]
        public IReadOnlyDictionary<string, JsonElement>? Values { get; set; }
    }
}
