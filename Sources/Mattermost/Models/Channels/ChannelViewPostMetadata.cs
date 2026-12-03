using Mattermost.Models.PropertySystem;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>Native metadata for posts returned by a channel view.</summary>
    public class ChannelViewPostMetadata
    {
        /// <summary>Property values for the requested group.</summary>
        [JsonPropertyName("property_values")]
        public IList<PropertyValue>? PropertyValues { get; set; }

        /// <summary>Whether requested property values could not be populated.</summary>
        [JsonPropertyName("property_values_unavailable")]
        public bool PropertyValuesUnavailable { get; set; }

        /// <summary>Other native post metadata.</summary>
        [JsonExtensionData]
        public IDictionary<string, JsonElement>? AdditionalData { get; set; }
    }
}
