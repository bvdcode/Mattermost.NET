using System.Collections.Generic;

namespace Mattermost.Models
{
    /// <summary>Post delivery audit logging configuration.</summary>
    public class DeliveryTrackingConfig
    {
        /// <summary>Whether post delivery is logged.</summary>
        public bool Enable { get; set; }

        /// <summary>Whether tracking includes all channels.</summary>
        public bool EnableForAllChannels { get; set; }

        /// <summary>The configured list of tracked channels.</summary>
        public IReadOnlyList<string>? ChannelIds { get; set; }
    }
}
