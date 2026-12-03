namespace Mattermost.Enums
{
    /// <summary>The diagnostic to run against an LDAP directory.</summary>
    public enum LdapDiagnosticTest
    {
        /// <summary>Check the configured LDAP filters.</summary>
        Filters,

        /// <summary>Check the configured user attributes.</summary>
        Attributes,

        /// <summary>Check the configured group attributes.</summary>
        GroupAttributes
    }
}
