using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>Channels missing a value for a specific attribute.</summary>
    public class ChannelsMissingAttributeValuePage
    {
        /// <summary>Channels on this page.</summary>
        [JsonPropertyName("channels")]
        public IList<ChannelMissingAttributeValue> Channels { get; set; } = new List<ChannelMissingAttributeValue>();

        /// <summary>Number of matching channels across all pages.</summary>
        [JsonPropertyName("total_count")]
        public long TotalCount { get; set; }
    }
}
