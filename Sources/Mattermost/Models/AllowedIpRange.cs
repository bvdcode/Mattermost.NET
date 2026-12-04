using System.Text.Json.Serialization;

namespace Mattermost.Models
{
    /// <summary>An IP range in a workspace's IP filter settings.</summary>
    public class AllowedIpRange
    {
        /// <summary>IPv4 or IPv6 address range in CIDR notation.</summary>
        [JsonPropertyName("cidr_block")]
        public string CidrBlock { get; set; } = string.Empty;

        /// <summary>Label describing the range.</summary>
        [JsonPropertyName("description")]
        public string Description { get; set; } = string.Empty;

        /// <summary>Whether the range is currently enabled.</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>Native identifier of the owner, when assigned by Mattermost.</summary>
        [JsonPropertyName("owner_id")]
        public string OwnerId { get; set; } = string.Empty;
    }
}
