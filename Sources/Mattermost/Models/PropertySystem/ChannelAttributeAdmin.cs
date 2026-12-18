using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>A channel administrator who can supply a missing attribute.</summary>
    public class ChannelAttributeAdmin
    {
        /// <summary>User identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Account username.</summary>
        [JsonPropertyName("username")]
        public string Username { get; set; } = string.Empty;

        /// <summary>Given name.</summary>
        [JsonPropertyName("first_name")]
        public string FirstName { get; set; } = string.Empty;

        /// <summary>Family name.</summary>
        [JsonPropertyName("last_name")]
        public string LastName { get; set; } = string.Empty;

        /// <summary>Account nickname.</summary>
        [JsonPropertyName("nickname")]
        public string Nickname { get; set; } = string.Empty;
    }
}
