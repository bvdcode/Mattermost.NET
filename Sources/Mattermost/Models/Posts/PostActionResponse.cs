using System.Text.Json.Serialization;

namespace Mattermost.Models.Posts
{
    /// <summary>Result of performing an interactive post action.</summary>
    public class PostActionResponse
    {
        /// <summary>Status reported by Mattermost.</summary>
        [JsonPropertyName("status")]
        public string Status { get; set; } = string.Empty;

        /// <summary>Trigger identifier issued by Mattermost, when present.</summary>
        [JsonPropertyName("trigger_id")]
        public string? TriggerId { get; set; }

        /// <summary>Location returned by the integration, when present.</summary>
        [JsonPropertyName("goto_location")]
        public string? GotoLocation { get; set; }
    }
}
