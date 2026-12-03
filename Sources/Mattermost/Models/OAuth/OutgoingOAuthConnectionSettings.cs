using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.OAuth
{
    /// <summary>Fields accepted by outgoing OAuth connection operations. Null fields are omitted.</summary>
    public class OutgoingOAuthConnectionSettings
    {
        /// <summary>Connection name.</summary>
        [JsonPropertyName("name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? Name { get; set; }

        /// <summary>OAuth client identifier.</summary>
        [JsonPropertyName("client_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ClientId { get; set; }

        /// <summary>OAuth client secret. Supply a value only when needed.</summary>
        [JsonPropertyName("client_secret")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ClientSecret { get; set; }

        /// <summary>Username for a password grant.</summary>
        [JsonPropertyName("credentials_username")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CredentialsUsername { get; set; }

        /// <summary>Password for a password grant.</summary>
        [JsonPropertyName("credentials_password")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? CredentialsPassword { get; set; }

        /// <summary>OAuth token endpoint URL.</summary>
        [JsonPropertyName("oauth_token_url")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? OAuthTokenUrl { get; set; }

        /// <summary>Native grant type, client_credentials or password.</summary>
        [JsonPropertyName("grant_type")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? GrantType { get; set; }

        /// <summary>Audiences for which the connection can be used.</summary>
        [JsonPropertyName("audiences")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IList<string>? Audiences { get; set; }
    }
}
