using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>An advisory decision for rendering one action.</summary>
    public class AccessControlActionDecision
    {
        /// <summary>Whether the action is currently allowed for display.</summary>
        [JsonPropertyName("allowed")]
        public bool Allowed { get; set; }

        /// <summary>Whether the server evaluated the decision.</summary>
        [JsonPropertyName("evaluated")]
        public bool Evaluated { get; set; }

        /// <summary>Native decision reason, when available.</summary>
        [JsonPropertyName("reason")]
        public string? Reason { get; set; }
    }
}
