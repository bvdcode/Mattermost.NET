using System.Text.Json;
using System.Text.Json.Serialization;

namespace Mattermost.Models.AccessControl
{
    /// <summary>Details of a rule contributing to a simulated decision.</summary>
    public class AccessControlSimulationContribution
    {
        /// <summary>Native origin of the contribution.</summary>
        [JsonPropertyName("source")]
        public string Source { get; set; } = string.Empty;

        /// <summary>Native outcome of this rule, when supplied.</summary>
        [JsonPropertyName("outcome")]
        public string? Outcome { get; set; }

        /// <summary>Identifier of the contributing policy, when available.</summary>
        [JsonPropertyName("policy_id")]
        public string? PolicyId { get; set; }

        /// <summary>Display name of the contributing policy.</summary>
        [JsonPropertyName("policy_name")]
        public string? PolicyName { get; set; }

        /// <summary>Name of the rule that contributed to the decision.</summary>
        [JsonPropertyName("rule_name")]
        public string? RuleName { get; set; }

        /// <summary>Role that the rule targets.</summary>
        [JsonPropertyName("role")]
        public string? Role { get; set; }

        /// <summary>Rule expression, when visible to the requester.</summary>
        [JsonPropertyName("expression")]
        public string? Expression { get; set; }

        /// <summary>Native evaluation tree, when returned.</summary>
        [JsonPropertyName("evaluation_tree")]
        public JsonElement? EvaluationTree { get; set; }

        /// <summary>Native contributing sibling rules, when returned.</summary>
        [JsonPropertyName("merged_rules")]
        public JsonElement? MergedRules { get; set; }
    }
}
