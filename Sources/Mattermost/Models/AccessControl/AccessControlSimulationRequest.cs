using System;
using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>A dry run of a draft policy against selected users.</summary>
    public class AccessControlSimulationRequest
    {
        /// <summary>The draft policy. The simulation does not save it.</summary>
        [JsonPropertyName("policy")]
        public AccessControlPolicy Policy { get; set; } = new AccessControlPolicy();

        /// <summary>Actions to evaluate.</summary>
        [JsonPropertyName("actions")]
        public IReadOnlyList<string> Actions { get; set; } = Array.Empty<string>();

        /// <summary>Named rule being edited, when simulating an individual rule.</summary>
        [JsonPropertyName("rule_name")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? RuleName { get; set; }

        /// <summary>Channel for the evaluation context, when applicable.</summary>
        [JsonPropertyName("channel_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? ChannelId { get; set; }

        /// <summary>Team for the evaluation context, when applicable.</summary>
        [JsonPropertyName("team_id")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? TeamId { get; set; }

        /// <summary>Users whose access the server should simulate.</summary>
        [JsonPropertyName("users")]
        public IReadOnlyList<AccessControlSimulationUser> Users { get; set; } = Array.Empty<AccessControlSimulationUser>();

        /// <summary>Native evaluation scope: this_rule or all. Null uses the server default.</summary>
        [JsonPropertyName("evaluation_scope")]
        [JsonIgnore(Condition = JsonIgnoreCondition.WhenWritingNull)]
        public string? EvaluationScope { get; set; }
    }
}
