using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.OAuth
{
    /// <summary>A client created through Mattermost OAuth Dynamic Client Registration.</summary>
    public class OAuthClientRegistration
    {
        /// <summary>Registered client identifier.</summary>
        [JsonPropertyName("client_id")]
        public string ClientId { get; set; } = string.Empty;

        /// <summary>Secret issued to a confidential client, or null for a public client.</summary>
        [JsonPropertyName("client_secret")]
        public string? ClientSecret { get; set; }

        /// <summary>Registered redirect URIs.</summary>
        [JsonPropertyName("redirect_uris")]
        public IReadOnlyList<string> RedirectUris { get; set; } = Array.Empty<string>();

        /// <summary>Auth method the client must use at the token endpoint.</summary>
        [JsonPropertyName("token_endpoint_auth_method")]
        public string TokenEndpointAuthMethod { get; set; } = string.Empty;

        /// <summary>Supported grant types for this client.</summary>
        [JsonPropertyName("grant_types")]
        public IReadOnlyList<string> GrantTypes { get; set; } = Array.Empty<string>();

        /// <summary>Supported authorization response types.</summary>
        [JsonPropertyName("response_types")]
        public IReadOnlyList<string> ResponseTypes { get; set; } = Array.Empty<string>();

        /// <summary>Server-reported OAuth scope string, when present.</summary>
        [JsonPropertyName("scope")]
        public string? Scope { get; set; }

        /// <summary>Registered client name, when present.</summary>
        [JsonPropertyName("client_name")]
        public string? ClientName { get; set; }

        /// <summary>Registered client homepage, when present.</summary>
        [JsonPropertyName("client_uri")]
        public string? ClientUri { get; set; }
    }
}
