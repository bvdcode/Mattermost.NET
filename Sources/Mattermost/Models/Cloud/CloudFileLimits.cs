using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Cloud file storage limits.</summary>
    public class CloudFileLimits
    {
        /// <summary>Native total storage limit.</summary>
        [JsonPropertyName("total_storage")]
        public long? TotalStorage { get; set; }
    }
}
