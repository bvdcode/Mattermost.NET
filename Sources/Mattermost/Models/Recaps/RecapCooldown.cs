using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>Cooldown before another recap can be requested.</summary>
    public class RecapCooldown
    {
        /// <summary>Whether the cooldown is active.</summary>
        [JsonPropertyName("is_active")]
        public bool IsActive { get; set; }

        /// <summary>Next allowed request time in Unix milliseconds.</summary>
        [JsonPropertyName("available_at")]
        public long AvailableAt { get; set; }

        /// <summary>How many seconds remain before the next allowed request.</summary>
        [JsonPropertyName("retry_after_seconds")]
        public int RetryAfterSeconds { get; set; }
    }
}
