using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A native property field definition, including custom profile fields.</summary>
    public class PropertyField
    {
        /// <summary>Field identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Property group identifier.</summary>
        [JsonPropertyName("group_id")]
        public string GroupId { get; set; } = string.Empty;

        /// <summary>Field name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Native field type, such as text, select or date.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Group-specific attributes, such as choices, visibility and display label.</summary>
        [JsonPropertyName("attrs")]
        public IDictionary<string, JsonElement>? Attributes { get; set; }

        /// <summary>Identifier of the field's scope, when scoped to a team or channel.</summary>
        [JsonPropertyName("target_id")]
        public string TargetId { get; set; } = string.Empty;

        /// <summary>Scope level, such as system, team or channel.</summary>
        [JsonPropertyName("target_type")]
        public string TargetType { get; set; } = string.Empty;

        /// <summary>Type of object to which the field applies.</summary>
        [JsonPropertyName("object_type")]
        public string ObjectType { get; set; } = string.Empty;

        /// <summary>Whether the server marks the field as protected.</summary>
        [JsonPropertyName("protected")]
        public bool IsProtected { get; set; }

        /// <summary>Native permission level for editing the field definition.</summary>
        [JsonPropertyName("permission_field")]
        public string? PermissionField { get; set; }

        /// <summary>Native permission level for setting field values.</summary>
        [JsonPropertyName("permission_values")]
        public string? PermissionValues { get; set; }

        /// <summary>Native permission level for managing select options.</summary>
        [JsonPropertyName("permission_options")]
        public string? PermissionOptions { get; set; }

        /// <summary>Source template identifier for a linked field.</summary>
        [JsonPropertyName("linked_field_id")]
        public string? LinkedFieldId { get; set; }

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

        /// <summary>Identifier of the last user to update the field.</summary>
        [JsonPropertyName("updated_by")]
        public string UpdatedBy { get; set; } = string.Empty;
    }
}
