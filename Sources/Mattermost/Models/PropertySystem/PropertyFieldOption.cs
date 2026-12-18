using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>One choice in a select or hierarchical property field.</summary>
    public class PropertyFieldOption
    {
        /// <summary>Server-assigned identifier, required when updating an option.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Unique name within the field. Required on every write.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Null keeps the previous color on update. An empty string clears it.</summary>
        [JsonPropertyName("color")]
        public string? Color { get; set; }

        /// <summary>Additional attributes. Omit to keep them, or pass an empty dictionary to clear them.</summary>
        [JsonPropertyName("attrs")]
        public IDictionary<string, JsonElement>? Attributes { get; set; }

        /// <summary>Parent names on a graph field. Omit to keep links, or pass an empty list to remove them.</summary>
        [JsonPropertyName("parents")]
        public IList<string>? Parents { get; set; }

        /// <summary>Whether the option is inherited from a template and must be edited there.</summary>
        [JsonPropertyName("read_only")]
        public bool IsReadOnly { get; set; }

        /// <summary>Server-assigned creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }
    }
}
