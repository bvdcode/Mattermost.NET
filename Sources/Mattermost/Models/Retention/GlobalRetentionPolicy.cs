using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>The server-wide message and file retention settings.</summary>
    public class GlobalRetentionPolicy
    {
        /// <summary>Whether the server automatically deletes expired messages.</summary>
        [JsonPropertyName("message_deletion_enabled")]
        public bool MessageDeletionEnabled { get; set; }

        /// <summary>Whether the server automatically deletes expired files.</summary>
        [JsonPropertyName("file_deletion_enabled")]
        public bool FileDeletionEnabled { get; set; }

        /// <summary>Message retention cutoff as a Unix millisecond timestamp.</summary>
        [JsonPropertyName("message_retention_cutoff")]
        public long MessageRetentionCutoff { get; set; }

        /// <summary>File retention cutoff as a Unix millisecond timestamp.</summary>
        [JsonPropertyName("file_retention_cutoff")]
        public long FileRetentionCutoff { get; set; }
    }
}
