using System.Text.Json.Serialization;

namespace Mattermost.Models
{
    /// <summary>Version and identity information for a Mattermost cluster node.</summary>
    public class ClusterNodeStatus
    {
        /// <summary>Node identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Mattermost server version.</summary>
        [JsonPropertyName("version")]
        public string Version { get; set; } = string.Empty;

        /// <summary>Database schema version seen by the node.</summary>
        [JsonPropertyName("schema_version")]
        public string SchemaVersion { get; set; } = string.Empty;

        /// <summary>Hash of the node's configuration.</summary>
        [JsonPropertyName("config_hash")]
        public string ConfigHash { get; set; } = string.Empty;

        /// <summary>IP address reported by the node.</summary>
        [JsonPropertyName("ipaddress")]
        public string IpAddress { get; set; } = string.Empty;

        /// <summary>Hostname reported by the node.</summary>
        [JsonPropertyName("hostname")]
        public string Hostname { get; set; } = string.Empty;
    }
}
