using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>A channel shared through Mattermost federation.</summary>
    public class SharedChannel
    {
        /// <summary>Shared channel identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Local team identifier.</summary>
        [JsonPropertyName("team_id")]
        public string TeamId { get; set; } = string.Empty;

        /// <summary>Whether this server hosts the shared channel.</summary>
        [JsonPropertyName("home")]
        public bool IsHome { get; set; }

        /// <summary>Whether the shared channel is read-only.</summary>
        [JsonPropertyName("readonly")]
        public bool IsReadOnly { get; set; }

        /// <summary>Shared channel name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Shared channel display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Shared channel purpose.</summary>
        [JsonPropertyName("purpose")]
        public string Purpose { get; set; } = string.Empty;

        /// <summary>Shared channel header.</summary>
        [JsonPropertyName("header")]
        public string Header { get; set; } = string.Empty;

        /// <summary>User who created the shared channel.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Source server identifier for a channel hosted remotely.</summary>
        [JsonPropertyName("remote_id")]
        public string? RemoteId { get; set; }
    }
}
