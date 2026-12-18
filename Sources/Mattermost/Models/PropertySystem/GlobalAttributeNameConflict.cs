using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>An existing user attribute with a conflicting name.</summary>
    public class GlobalAttributeNameConflict
    {
        /// <summary>Conflicting field.</summary>
        [JsonPropertyName("field")]
        public PropertyField Field { get; set; } = null!;

        /// <summary>Template linked to the conflicting field, if any.</summary>
        [JsonPropertyName("owner_template")]
        public PropertyField? OwnerTemplate { get; set; }

        /// <summary>Whether the names match exactly.</summary>
        [JsonPropertyName("exact")]
        public bool Exact { get; set; }
    }
}
