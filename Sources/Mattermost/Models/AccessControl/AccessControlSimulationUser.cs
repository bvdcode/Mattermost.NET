using System.Collections.Generic;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A user included in a policy dry run.</summary>
    public class AccessControlSimulationUser
    {
        /// <summary>Identifier of the user to evaluate.</summary>
        [JsonPropertyName("user_id")]
        public string UserId { get; set; } = string.Empty;

        /// <summary>Optional values to simulate in this user's session context only.</summary>
        [JsonPropertyName("session_overrides")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public IReadOnlyDictionary<string, JsonElement>? SessionOverrides { get; set; }
    }
}
