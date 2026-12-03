using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.OAuth
{
    /// <summary>An outgoing OAuth connection returned by Mattermost. Passwords and client secrets are not returned.</summary>
    public class OutgoingOAuthConnection
    {
        /// <summary>Connection identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>User who created the connection.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Connection name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>OAuth client identifier.</summary>
        [JsonPropertyName("client_id")]
        public string ClientId { get; set; } = string.Empty;

        /// <summary>Username for a password grant, if returned.</summary>
        [JsonPropertyName("credentials_username")]
        public string? CredentialsUsername { get; set; }

        /// <summary>URL for requesting a token.</summary>
        [JsonPropertyName("oauth_token_url")]
        public string OAuthTokenUrl { get; set; } = string.Empty;

        /// <summary>Native grant type.</summary>
        [JsonPropertyName("grant_type")]
        public string GrantType { get; set; } = string.Empty;

        /// <summary>Audiences for which the connection can be used.</summary>
        [JsonPropertyName("audiences")]
        public IList<string> Audiences { get; set; } = new List<string>();
    }
}
