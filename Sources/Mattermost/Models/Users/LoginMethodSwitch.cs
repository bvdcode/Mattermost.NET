namespace Mattermost.Models.Users
{
    /// <summary>Input for changing a Mattermost account's authentication provider.</summary>
    public class LoginMethodSwitch
    {
        /// <summary>Current native provider name, for example email or saml.</summary>
        public string CurrentService { get; set; } = string.Empty;

        /// <summary>Requested native provider name.</summary>
        public string NewService { get; set; } = string.Empty;

        /// <summary>Account email address when required by the transition.</summary>
        public string? Email { get; set; }

        /// <summary>Current password when required by the transition.</summary>
        public string? Password { get; set; }

        /// <summary>Password for the requested provider when required.</summary>
        public string? NewPassword { get; set; }

        /// <summary>Current one-time MFA code, if enabled.</summary>
        public string? MfaCode { get; set; }

        /// <summary>LDAP login identifier when switching to or from LDAP.</summary>
        public string? LdapId { get; set; }
    }
}
