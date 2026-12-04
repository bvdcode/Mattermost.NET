using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Cloud installation metadata.</summary>
    public class CloudInstallation
    {
        /// <summary>Installation identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Native installation state.</summary>
        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;

        /// <summary>Configured IP ranges, when present.</summary>
        [JsonPropertyName("allowed_ip_ranges")]
        public IReadOnlyList<AllowedIpRange>? AllowedIpRanges { get; set; }
    }
}
