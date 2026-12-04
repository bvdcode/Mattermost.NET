namespace Mattermost.Models.ContentFlagging
{
    /// <summary>System-wide settings for content flagging and review.</summary>
    public class ContentFlaggingConfig
    {
        /// <summary>Whether content flagging is active.</summary>
        public bool? EnableContentFlagging { get; set; }

        /// <summary>Rules for notifying people about a flagged post.</summary>
        public ContentFlaggingNotificationSettings? NotificationSettings { get; set; }

        /// <summary>Settings for filing and reviewing reports.</summary>
        public ContentFlaggingAdditionalSettings? AdditionalSettings { get; set; }

        /// <summary>Global and team-specific rules for selecting reviewers.</summary>
        public ContentFlaggingReviewerSettings? ReviewerSettings { get; set; }
    }
}
