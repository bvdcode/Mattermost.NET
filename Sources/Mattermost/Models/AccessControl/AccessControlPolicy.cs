using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A Mattermost attribute-based access control policy.</summary>
    public class AccessControlPolicy
    {
        /// <summary>Policy identifier. A channel or team policy uses that resource's ID.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Policy display name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Native policy type: parent, channel, team, or permission.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Native active flag. The bulk auto-add operation mirrors membership auto-add in this field.</summary>
        [JsonPropertyName("active")]
        public bool Active { get; set; }

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Server-assigned policy revision.</summary>
        [JsonPropertyName("revision")]
        public int Revision { get; set; }

        /// <summary>Native policy format version.</summary>
        [JsonPropertyName("version")]
        public string? Version { get; set; }

        /// <summary>Roles to which the policy applies, when present.</summary>
        [JsonPropertyName("roles")]
        public IReadOnlyList<string>? Roles { get; set; }

        /// <summary>Identifiers of imported policies.</summary>
        [JsonPropertyName("imports")]
        public IReadOnlyList<string>? Imports { get; set; }

        /// <summary>Access rules on this policy.</summary>
        [JsonPropertyName("rules")]
        public IReadOnlyList<AccessControlPolicyRule>? Rules { get; set; }

        /// <summary>Delegation scope, such as team. An empty scope is system-wide.</summary>
        [JsonPropertyName("scope")]
        public string? Scope { get; set; }

        /// <summary>Identifier of the delegation scope, when present.</summary>
        [JsonPropertyName("scope_id")]
        public string? ScopeId { get; set; }

        /// <summary>Native policy properties.</summary>
        [JsonPropertyName("props")]
        public IReadOnlyDictionary<string, JsonElement>? Properties { get; set; }
    }
}
