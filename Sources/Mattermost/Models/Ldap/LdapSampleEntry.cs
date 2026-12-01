using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Ldap
{
    /// <summary>A sample directory entry returned by an LDAP diagnostic.</summary>
    public class LdapSampleEntry
    {
        /// <summary>The entry's LDAP distinguished name.</summary>
        [JsonPropertyName("dn")]
        public string DistinguishedName { get; set; } = string.Empty;

        /// <summary>The sample user's username, if returned.</summary>
        [JsonPropertyName("username")]
        public string? Username { get; set; }

        /// <summary>The sample user's email address, if returned.</summary>
        [JsonPropertyName("email")]
        public string? Email { get; set; }

        /// <summary>The sample user's first name, if returned.</summary>
        [JsonPropertyName("first_name")]
        public string? FirstName { get; set; }

        /// <summary>The sample user's last name, if returned.</summary>
        [JsonPropertyName("last_name")]
        public string? LastName { get; set; }

        /// <summary>The identifier reported by the diagnostic, if available.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>The display name, if returned.</summary>
        [JsonPropertyName("display_name")]
        public string? DisplayName { get; set; }

        /// <summary>The attribute names and values included by the diagnostic.</summary>
        [JsonPropertyName("available_attributes")]
        public IDictionary<string, string>? AvailableAttributes { get; set; }
    }
}
