namespace Mattermost.Models.PropertySystem
{
    /// <summary>Scope and paging for property-field lists and searches.</summary>
    public class PropertyFieldQuery : PropertyPageOptions
    {
        /// <summary>Include system, team, and channel fields for this channel.</summary>
        public string? ChannelId { get; set; }

        /// <summary>Include system and team fields for this team, unless a channel is specified.</summary>
        public string? TeamId { get; set; }

        /// <summary>Search exactly this scope type, such as system, team or channel. Cannot be combined with ChannelId or TeamId.</summary>
        public string? TargetType { get; set; }

        /// <summary>Target of the exact scope. Required for team and channel scopes.</summary>
        public string? TargetId { get; set; }
    }
}
