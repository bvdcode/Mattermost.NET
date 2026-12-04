using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>The server's dry-run evaluation of a draft access control policy.</summary>
    public class AccessControlSimulationResult
    {
        /// <summary>Individual user results.</summary>
        [JsonPropertyName("results")]
        public IReadOnlyList<AccessControlSimulationUserResult>? Results { get; set; }

        /// <summary>Number of users evaluated.</summary>
        [JsonPropertyName("total")]
        public long Total { get; set; }
    }
}
