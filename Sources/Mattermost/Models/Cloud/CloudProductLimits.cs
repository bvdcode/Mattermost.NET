using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Native workspace limits; omitted categories and null values are not zero.</summary>
    public class CloudProductLimits
    {
        /// <summary>Limits on uploaded files.</summary>
        [JsonPropertyName("files")]
        public CloudFileLimits? Files { get; set; }

        /// <summary>Message history limits.</summary>
        [JsonPropertyName("messages")]
        public CloudMessageLimits? Messages { get; set; }

        /// <summary>Limits on active teams.</summary>
        [JsonPropertyName("teams")]
        public CloudTeamLimits? Teams { get; set; }
    }
}
