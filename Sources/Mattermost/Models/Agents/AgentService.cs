using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>A language-model service available through the Mattermost agents bridge.</summary>
    public class AgentService
    {
        /// <summary>Service identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Configured service name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Native service type.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;
    }
}
