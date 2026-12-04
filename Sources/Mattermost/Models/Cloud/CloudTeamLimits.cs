using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Cloud team limits.</summary>
    public class CloudTeamLimits
    {
        /// <summary>Native limit on active teams.</summary>
        [JsonPropertyName("active")]
        public int? Active { get; set; }
    }
}
