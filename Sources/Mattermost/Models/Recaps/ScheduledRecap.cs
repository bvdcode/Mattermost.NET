using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>A recap schedule and the run state managed by Mattermost.</summary>
    public class ScheduledRecap : ScheduledRecapSettings
    {
        /// <summary>Schedule identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Identifier of the user who owns the schedule.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Next run time in Unix milliseconds.</summary>
        [JsonPropertyName("next_run_at")]
        public long NextRunAt { get; set; }

        /// <summary>Last run time in Unix milliseconds.</summary>
        [JsonPropertyName("last_run_at")]
        public long LastRunAt { get; set; }

        /// <summary>Number of completed schedule runs.</summary>
        [JsonPropertyName("run_count")]
        public int RunCount { get; set; }

        /// <summary>Whether the schedule is active.</summary>
        [JsonPropertyName("enabled")]
        public bool Enabled { get; set; }

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero if not deleted.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }
    }
}
