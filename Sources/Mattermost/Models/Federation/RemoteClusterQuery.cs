namespace Mattermost.Models.Federation
{
    /// <summary>Filters for listing secure connections.</summary>
    public class RemoteClusterQuery
    {
        /// <summary>Whether to omit servers that are offline.</summary>
        public bool ExcludeOffline { get; set; }

        /// <summary>Only include servers invited to this channel.</summary>
        public string? InChannelId { get; set; }

        /// <summary>Only include servers not invited to this channel.</summary>
        public string? NotInChannelId { get; set; }

        /// <summary>Filter by native federation topic.</summary>
        public string? Topic { get; set; }

        /// <summary>Filter by the user who created the connection.</summary>
        public string? CreatorId { get; set; }

        /// <summary>Only include confirmed connections.</summary>
        public bool OnlyConfirmed { get; set; }

        /// <summary>Filter by the managing plugin identifier.</summary>
        public string? PluginId { get; set; }

        /// <summary>Only include plugin-managed connections.</summary>
        public bool OnlyPlugins { get; set; }

        /// <summary>Exclude plugin-managed connections.</summary>
        public bool ExcludePlugins { get; set; }

        /// <summary>Include previously deleted connections.</summary>
        public bool IncludeDeleted { get; set; }
    }
}
