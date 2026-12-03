using Mattermost.Models.Channels;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>An administrative channel result with the assigned retention policy.</summary>
    public class RetentionPolicyChannel : ChannelWithTeamData
    {
        /// <summary>Assigned retention policy identifier when returned by the server.</summary>
        [JsonPropertyName("policy_id")]
        public string? PolicyId { get; set; }
    }
}
