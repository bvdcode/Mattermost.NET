using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>An attribute Mattermost expects the client to collect for a session.</summary>
    public class SessionAttributeManifestEntry
    {
        /// <summary>Attribute name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Native attribute type.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Attribute lifetime in seconds.</summary>
        [JsonPropertyName("ttl_seconds")]
        public int TtlSeconds { get; set; }

        /// <summary>Grace period after expiration in seconds.</summary>
        [JsonPropertyName("grace_period_seconds")]
        public int GracePeriodSeconds { get; set; }

        /// <summary>Client platforms for which the attribute is defined.</summary>
        [JsonPropertyName("platforms")]
        public IReadOnlyList<string>? Platforms { get; set; }

        /// <summary>Optional display label.</summary>
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }
    }
}
