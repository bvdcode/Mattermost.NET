using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models
{
    /// <summary>A result returned by the server's database integrity check.</summary>
    public class DatabaseIntegrityResult
    {
        /// <summary>Native result details. Shapes vary by the integrity check.</summary>
        [JsonPropertyName("data")]
        public JsonElement? Data { get; set; }

        /// <summary>Native error information when the check could not complete.</summary>
        [JsonPropertyName("err")]
        public JsonElement? Error { get; set; }
    }
}
