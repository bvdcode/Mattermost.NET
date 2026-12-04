using Mattermost.Models.Users;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Users matching an access control expression.</summary>
    public class AccessControlExpressionMatches
    {
        /// <summary>Matching users in the returned page.</summary>
        [JsonPropertyName("users")]
        public IReadOnlyList<User>? Users { get; set; }

        /// <summary>Total number of users matching the expression and search filters.</summary>
        [JsonPropertyName("total")]
        public long Total { get; set; }
    }
}
