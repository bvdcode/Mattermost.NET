using System.Text.Json.Serialization;

namespace Mattermost.Models.Responses
{
    /// <summary>A temporary signed link for downloading an export from Mattermost Cloud.</summary>
    public class PresignedExportUrl
    {
        /// <summary>Signed download URL. Anyone with the URL can use it until it expires.</summary>
        [JsonPropertyName("url")]
        public string Url { get; set; } = string.Empty;

        /// <summary>The duration for which the URL is valid, in nanoseconds.</summary>
        [JsonPropertyName("expiration")]
        public long ExpirationNanoseconds { get; set; }
    }
}
