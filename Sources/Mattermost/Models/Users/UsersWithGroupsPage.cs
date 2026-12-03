using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Users
{
    /// <summary>A page of team or channel members with group information.</summary>
    public class UsersWithGroupsPage
    {
        /// <summary>The total number of matching users.</summary>
        [JsonPropertyName("total_count")]
        public long TotalCount { get; set; }

        /// <summary>Users on the requested page. Can be null if Mattermost has no matching users.</summary>
        [JsonPropertyName("users")]
        public IList<UserWithGroups>? Users { get; set; }
    }
}
