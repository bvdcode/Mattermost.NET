using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Channels
{
    /// <summary>A page of channel views, optionally including the server's total.</summary>
    public class ChannelViewPage
    {
        /// <summary>Views in the requested page.</summary>
        [JsonPropertyName("views")]
        public IList<ChannelView> Views { get; set; } = new List<ChannelView>();

        /// <summary>Total views in the channel, if requested.</summary>
        [JsonPropertyName("total_count")]
        public long? TotalCount { get; set; }
    }
}
