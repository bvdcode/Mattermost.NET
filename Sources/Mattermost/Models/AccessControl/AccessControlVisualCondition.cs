using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>One condition in a visual access control expression.</summary>
    public class AccessControlVisualCondition
    {
        /// <summary>Left-hand attribute expression.</summary>
        [JsonPropertyName("attribute")]
        public string Attribute { get; set; } = string.Empty;

        /// <summary>Native comparison operator.</summary>
        [JsonPropertyName("operator")]
        public string Operator { get; set; } = string.Empty;

        /// <summary>Right-hand value, which may be a literal, an array, or another attribute reference.</summary>
        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }

        /// <summary>Native value type: zero for a literal, one for an attribute reference.</summary>
        [JsonPropertyName("value_type")]
        public int ValueType { get; set; }

        /// <summary>Native property type for the left-hand attribute.</summary>
        [JsonPropertyName("attribute_type")]
        public string? AttributeType { get; set; }

        /// <summary>Whether the server omitted values that the caller cannot see.</summary>
        [JsonPropertyName("has_masked_values")]
        public bool HasMaskedValues { get; set; }
    }
}
