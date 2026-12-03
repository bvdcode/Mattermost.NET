using Mattermost.Models.Groups;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Users
{
    /// <summary>A user and group information returned in a team or channel membership query.</summary>
    public class UserWithGroups : User
    {
        /// <summary>Groups associated with the returned user.</summary>
        [JsonPropertyName("groups")]
        public IList<Group>? Groups { get; set; }

        /// <summary>Whether the user has the scheme's guest role.</summary>
        [JsonPropertyName("scheme_guest")]
        public bool SchemeGuest { get; set; }

        /// <summary>Whether the user has the scheme's member role.</summary>
        [JsonPropertyName("scheme_user")]
        public bool SchemeUser { get; set; }

        /// <summary>Whether the user has the scheme's administrator role.</summary>
        [JsonPropertyName("scheme_admin")]
        public bool SchemeAdmin { get; set; }
    }
}
