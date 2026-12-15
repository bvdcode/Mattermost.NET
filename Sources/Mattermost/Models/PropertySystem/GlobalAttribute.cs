using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A global attribute and its assignments across resource types.</summary>
    public class GlobalAttribute
    {
        /// <summary>Template or standalone system field.</summary>
        [JsonPropertyName("field")]
        public PropertyField Field { get; set; } = null!;

        /// <summary>Resource types using the attribute.</summary>
        [JsonPropertyName("applies_to")]
        public IList<string> AppliesTo { get; set; } = new List<string>();

        /// <summary>Owners of the user field, when applicable.</summary>
        [JsonPropertyName("owners")]
        public IList<PropertyOwner>? Owners { get; set; }

        /// <summary>Source category: managed, plugin or external.</summary>
        [JsonPropertyName("source_kind")]
        public string SourceKind { get; set; } = string.Empty;

        /// <summary>External sources synchronizing this attribute.</summary>
        [JsonPropertyName("sync_sources")]
        public IList<string>? SyncSources { get; set; }

        /// <summary>Whether this is a classification marking.</summary>
        [JsonPropertyName("is_classification")]
        public bool IsClassification { get; set; }

        /// <summary>Conflicting user attribute, if any.</summary>
        [JsonPropertyName("name_conflict")]
        public GlobalAttributeNameConflict? NameConflict { get; set; }
    }
}
