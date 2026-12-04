using System.Text.Json.Serialization;

namespace Mattermost.Models.Users
{
    /// <summary>Sensitive session credentials returned by the native SSO code exchange.</summary>
    public class SsoSessionTokens
    {
        /// <summary>Session token for authentication.</summary>
        [JsonPropertyName("token")]
        public string Token { get; set; } = string.Empty;

        /// <summary>CSRF token for cookie-based requests.</summary>
        [JsonPropertyName("csrf")]
        public string CsrfToken { get; set; } = string.Empty;
    }
}
