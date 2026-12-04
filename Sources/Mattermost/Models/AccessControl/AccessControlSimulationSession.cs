using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>The simulated decision details for one session.</summary>
    public class AccessControlSimulationSession
    {
        /// <summary>Session identifier, when present.</summary>
        [JsonPropertyName("id")]
        public string? Id { get; set; }

        /// <summary>Visible client label, when present.</summary>
        [JsonPropertyName("device")]
        public string? Device { get; set; }

        /// <summary>Native network label, when present.</summary>
        [JsonPropertyName("network")]
        public string? Network { get; set; }

        /// <summary>Last activity time in Unix milliseconds.</summary>
        [JsonPropertyName("last_active_at")]
        public long LastActiveAt { get; set; }

        /// <summary>Per-action decisions for the session.</summary>
        [JsonPropertyName("decisions")]
        public IReadOnlyDictionary<string, AccessControlSimulationDecision>? Decisions { get; set; }

        /// <summary>Visible session attributes used in the evaluation.</summary>
        [JsonPropertyName("attributes")]
        public IReadOnlyDictionary<string, string>? Attributes { get; set; }
    }
}
