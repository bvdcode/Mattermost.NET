using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>Public metadata about a remote Mattermost server.</summary>
    public class RemoteClusterInfo
    {
        /// <summary>Remote server identifier.</summary>
        [JsonPropertyName("remote_id")]
        public string RemoteId { get; set; } = string.Empty;

        /// <summary>Remote server name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Remote server display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero while active.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Most recent ping time in Unix milliseconds.</summary>
        [JsonPropertyName("last_ping_at")]
        public long LastPingAt { get; set; }

        /// <summary>Remote server URL, if returned.</summary>
        [JsonPropertyName("site_url")]
        public string? SiteUrl { get; set; }
    }
}
