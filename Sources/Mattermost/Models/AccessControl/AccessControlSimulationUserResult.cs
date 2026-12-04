using Mattermost.Models.Users;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Policy simulation results for one user.</summary>
    public class AccessControlSimulationUserResult
    {
        /// <summary>User profile returned by the server.</summary>
        [JsonPropertyName("user")]
        public User? User { get; set; }

        /// <summary>Summary decisions keyed by native action name.</summary>
        [JsonPropertyName("decisions")]
        public IReadOnlyDictionary<string, AccessControlSimulationDecision>? Decisions { get; set; }

        /// <summary>Per-session details, when the server includes them.</summary>
        [JsonPropertyName("sessions")]
        public IReadOnlyList<AccessControlSimulationSession>? Sessions { get; set; }

        /// <summary>Visible user attributes used in the evaluation.</summary>
        [JsonPropertyName("attributes")]
        public IReadOnlyDictionary<string, string>? Attributes { get; set; }
    }
}
