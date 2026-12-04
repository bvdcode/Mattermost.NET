using System;
using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A named or membership rule on an access control policy.</summary>
    public class AccessControlPolicyRule
    {
        /// <summary>Native actions controlled by the rule.</summary>
        [JsonPropertyName("actions")]
        public IReadOnlyList<string> Actions { get; set; } = Array.Empty<string>();

        /// <summary>Common Expression Language expression evaluated by Mattermost.</summary>
        [JsonPropertyName("expression")]
        public string Expression { get; set; } = string.Empty;

        /// <summary>Display name for a permission rule.</summary>
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }

        /// <summary>Channel role targeted by a permission rule, when applicable.</summary>
        [JsonPropertyName("role")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Role { get; set; }

        /// <summary>Per-rule settings not evaluated as part of the expression.</summary>
        [JsonPropertyName("metadata")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, JsonElement>? Metadata { get; set; }
    }
}
