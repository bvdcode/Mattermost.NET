using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A field value attached to a Mattermost object.</summary>
    public class PropertyValue
    {
        /// <summary>Value identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Identifier of the object holding the value.</summary>
        [JsonPropertyName("target_id")]
        public string TargetId { get; set; } = string.Empty;

        /// <summary>Type of the object holding the value.</summary>
        [JsonPropertyName("target_type")]
        public string TargetType { get; set; } = string.Empty;

        /// <summary>Property group identifier.</summary>
        [JsonPropertyName("group_id")]
        public string GroupId { get; set; } = string.Empty;

        /// <summary>Property field identifier.</summary>
        [JsonPropertyName("field_id")]
        public string FieldId { get; set; } = string.Empty;

        /// <summary>Native JSON value. Its type depends on the field.</summary>
        [JsonPropertyName("value")]
        public JsonElement Value { get; set; }

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero while active.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Identifier of the creating user.</summary>
        [JsonPropertyName("created_by")]
        public string CreatedBy { get; set; } = string.Empty;

        /// <summary>Identifier of the last user to update the value.</summary>
        [JsonPropertyName("updated_by")]
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
