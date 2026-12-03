using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>Changes to a native property field. Null properties are omitted.</summary>
    public class PropertyFieldPatch
    {
        /// <summary>New field name.</summary>
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }

        /// <summary>New native field type. The server validates allowed transitions.</summary>
        [JsonPropertyName("type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Type { get; set; }

        /// <summary>Group-specific attribute changes.</summary>
        [JsonPropertyName("attrs")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IDictionary<string, JsonElement>? Attributes { get; set; }

        /// <summary>New native value-write permission, when the field allows changing it.</summary>
        [JsonPropertyName("permission_values")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? PermissionValues { get; set; }
    }
}
