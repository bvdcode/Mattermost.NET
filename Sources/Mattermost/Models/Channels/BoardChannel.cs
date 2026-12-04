using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>An integrated board and its channel metadata.</summary>
    public class BoardChannel
    {
        /// <summary>Board channel identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Team that owns the board.</summary>
        [JsonPropertyName("team_id")]
        public string TeamId { get; set; } = string.Empty;

        /// <summary>Native board type, BO for open or BP for private.</summary>
        [JsonPropertyName("type")]
        public string Type { get; set; } = string.Empty;

        /// <summary>Board display name.</summary>
        [JsonPropertyName("display_name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>Board name used in URLs.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Board header.</summary>
        [JsonPropertyName("header")]
        public string Header { get; set; } = string.Empty;

        /// <summary>Board purpose.</summary>
        [JsonPropertyName("purpose")]
        public string Purpose { get; set; } = string.Empty;

        /// <summary>User who created the board.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorUserId { get; set; } = string.Empty;
    }
}
