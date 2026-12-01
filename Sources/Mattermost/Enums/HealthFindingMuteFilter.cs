namespace Mattermost.Enums
{
    /// <summary>Which health findings to include by mute state.</summary>
    public enum HealthFindingMuteFilter
    {
        /// <summary>Return only findings that are not muted.</summary>
        Unmuted,

        /// <summary>Return both muted and unmuted findings.</summary>
        All,

        /// <summary>Return only muted findings.</summary>
        Muted
    }
}
