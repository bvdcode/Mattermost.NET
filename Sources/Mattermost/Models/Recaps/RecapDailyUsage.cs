using System.Text.Json.Serialization;

namespace Mattermost.Models.Recaps
{
    /// <summary>Daily recap usage and its reset time.</summary>
    public class RecapDailyUsage
    {
        /// <summary>Number of recaps used in the current window.</summary>
        [JsonPropertyName("used")]
        public int Used { get; set; }

        /// <summary>Daily limit, or negative one if unlimited.</summary>
        [JsonPropertyName("limit")]
        public int Limit { get; set; }

        /// <summary>Reset time in Unix milliseconds.</summary>
        [JsonPropertyName("reset_at")]
        public long ResetAt { get; set; }
    }
}
