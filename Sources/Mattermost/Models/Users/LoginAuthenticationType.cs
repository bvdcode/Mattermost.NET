using System.Text.Json.Serialization;

namespace Mattermost.Models.Users
{
    /// <summary>The server's response to a login-method query.</summary>
    public class LoginAuthenticationType
    {
        /// <summary>Native service name. Empty when no guest magic-link flow is indicated.</summary>
        [JsonPropertyName("auth_service")]
        public string AuthService { get; set; } = string.Empty;

        /// <summary>Whether the server reported the account as deactivated.</summary>
        [JsonPropertyName("is_deactivated")]
        public bool IsDeactivated { get; set; }
    }
}
