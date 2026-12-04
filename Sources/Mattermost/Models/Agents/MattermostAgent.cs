using System.Text.Json.Serialization;

namespace Mattermost.Models.Agents
{
    /// <summary>An agent available through the Mattermost agents bridge.</summary>
    public class MattermostAgent
    {
        /// <summary>Agent identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Name shown in Mattermost.</summary>
        [JsonPropertyName("displayName")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Username of the agent's bot account.</summary>
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        /// <summary>Identifier of the agent's language-model service.</summary>
        [JsonPropertyName("service_id")]
        public string ServiceId { get; set; } = string.Empty;

        /// <summary>Native service type.</summary>
        [JsonPropertyName("service_type")]
        public string ServiceType { get; set; } = string.Empty;

        /// <summary>Whether this is the default agent.</summary>
        [JsonPropertyName("is_default")]
        public bool IsDefault { get; set; }
    }
}
