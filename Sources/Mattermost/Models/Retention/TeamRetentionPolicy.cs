using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>Retention duration for a team accessible to a user.</summary>
    public class TeamRetentionPolicy
    {
        /// <summary>Team identifier.</summary>
        [JsonPropertyName("team_id")]
        public string TeamId { get; set; } = string.Empty;

        /// <summary>Number of days to retain posts. A negative value is indefinite.</summary>
        [JsonPropertyName("post_duration")]
        public long PostDurationDays { get; set; }
    }
}
