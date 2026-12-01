using System.Text.Json.Serialization;

namespace Mattermost.Models.Ldap
{
    /// <summary>A group in the configured LDAP directory, linked or unlinked in Mattermost.</summary>
    public class LdapGroup
    {
        /// <summary>The LDAP group's primary key.</summary>
        [JsonPropertyName("primary_key")]
        public string RemoteId { get; set; } = string.Empty;

        /// <summary>The group's name in LDAP.</summary>
        [JsonPropertyName("name")]
        public string DisplayName { get; set; } = string.Empty;

        /// <summary>The corresponding Mattermost group ID, or null if unlinked.</summary>
        [JsonPropertyName("mattermost_group_id")]
        public string? MattermostGroupId { get; set; }

        /// <summary>Whether the linked group has team or channel sync associations, or null if unlinked.</summary>
        [JsonPropertyName("has_syncables")]
        public bool? HasSyncables { get; set; }
    }
}
