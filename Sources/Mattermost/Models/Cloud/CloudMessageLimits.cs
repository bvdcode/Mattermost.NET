using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>Cloud message history limits.</summary>
    public class CloudMessageLimits
    {
        /// <summary>Native history limit.</summary>
        [JsonPropertyName("history")]
        public int? History { get; set; }
    }
}
