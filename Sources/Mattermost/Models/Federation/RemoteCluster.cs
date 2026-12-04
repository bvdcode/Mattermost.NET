using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>Administrative metadata for a secure connection, without authentication tokens.</summary>
    public class RemoteCluster : RemoteClusterInfo
    {
        /// <summary>Team where the server places incoming shared channels by default.</summary>
        [JsonPropertyName("default_team_id")]
        public string DefaultTeamId { get; set; } = string.Empty;

        /// <summary>Most recent global user synchronization time in Unix milliseconds.</summary>
        [JsonPropertyName("last_global_user_sync_at")]
        public long LastGlobalUserSyncAt { get; set; }

        /// <summary>Native list of supported topics.</summary>
        [JsonPropertyName("topics")]
        public string Topics { get; set; } = string.Empty;

        /// <summary>Identifier of the user who created the connection.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>Identifier of the managing plugin, when applicable.</summary>
        [JsonPropertyName("plugin_id")]
        public string? PluginId { get; set; }

        /// <summary>Native connection option flags.</summary>
        [JsonPropertyName("options")]
        public uint Options { get; set; }
    }
}
