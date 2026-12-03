using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Ldap
{
    /// <summary>A page of LDAP groups and the total number of matching groups.</summary>
    public class LdapGroupPage
    {
        /// <summary>The total number of groups matching the filters.</summary>
        [JsonPropertyName("count")]
        public int TotalCount { get; set; }

        /// <summary>The groups on this page.</summary>
        [JsonPropertyName("groups")]
        public IList<LdapGroup> Groups { get; set; } = new List<LdapGroup>();
    }
}
