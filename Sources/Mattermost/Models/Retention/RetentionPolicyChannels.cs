using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Retention
{
    /// <summary>A page of channels assigned to a retention policy.</summary>
    public class RetentionPolicyChannels
    {
        /// <summary>Channels in the requested page, including team metadata and the assigned policy.</summary>
        [JsonPropertyName("channels")]
        public IList<RetentionPolicyChannel> Channels { get; set; } = new List<RetentionPolicyChannel>();

        /// <summary>Total assigned channels.</summary>
        [JsonPropertyName("total_count")]
        public long TotalCount { get; set; }
    }
}
