using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>An owner of a property field and the scope of its access.</summary>
    public class PropertyOwner
    {
        /// <summary>Owner identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Owner type.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Scopes assigned to this owner.</summary>
        [JsonPropertyName("scopes")]
        public IList<string>? Scopes { get; set; }

        /// <summary>Allowed actions. An absent or empty list grants all actions.</summary>
        [JsonPropertyName("allow")]
        public IList<string>? Allow { get; set; }
    }
}
