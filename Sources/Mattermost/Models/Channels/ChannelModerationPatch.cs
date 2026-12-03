namespace Mattermost.Models.Channels
{
    /// <summary>Selected role changes to a single channel moderation permission.</summary>
    public class ChannelModerationPatch
    {
        /// <summary>The native Mattermost permission name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Whether guests should have this permission. Null leaves it unchanged.</summary>
        public bool? Guests { get; set; }

        /// <summary>Whether members should have this permission. Null leaves it unchanged.</summary>
        public bool? Members { get; set; }
    }
}
