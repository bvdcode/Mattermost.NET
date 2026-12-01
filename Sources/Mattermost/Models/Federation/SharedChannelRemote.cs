using System.Text.Json.Serialization;

namespace Mattermost.Models.Federation
{
    /// <summary>A channel's sharing relationship with a remote server.</summary>
    public class SharedChannelRemote
    {
        /// <summary>Relationship identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Shared channel identifier.</summary>
        [JsonPropertyName("channel_id")]
        public string ChannelId { get; set; } = string.Empty;

        /// <summary>User who created the relationship.</summary>
        [JsonPropertyName("creator_id")]
        public string CreatorId { get; set; } = string.Empty;

        /// <summary>Creation time in Unix milliseconds.</summary>
        [JsonPropertyName("create_at")]
        public long CreatedAt { get; set; }

        /// <summary>Last update time in Unix milliseconds.</summary>
        [JsonPropertyName("update_at")]
        public long UpdatedAt { get; set; }

        /// <summary>Deletion time in Unix milliseconds, or zero while active.</summary>
        [JsonPropertyName("delete_at")]
        public long DeletedAt { get; set; }

        /// <summary>Whether the invitation was accepted.</summary>
        [JsonPropertyName("is_invite_accepted")]
        public bool IsInviteAccepted { get; set; }

        /// <summary>Whether the invitation was confirmed.</summary>
        [JsonPropertyName("is_invite_confirmed")]
        public bool IsInviteConfirmed { get; set; }

        /// <summary>Remote server identifier.</summary>
        [JsonPropertyName("remote_id")]
        public string RemoteId { get; set; } = string.Empty;

        /// <summary>Latest synchronized post update time in Unix milliseconds.</summary>
        [JsonPropertyName("last_post_update_at")]
        public long LastPostUpdateAt { get; set; }

        /// <summary>Identifier of the last synchronized updated post.</summary>
        [JsonPropertyName("last_post_id")]
        public string LastPostId { get; set; } = string.Empty;

        /// <summary>Latest synchronized post creation time in Unix milliseconds.</summary>
        [JsonPropertyName("last_post_create_at")]
        public long LastPostCreateAt { get; set; }

        /// <summary>Identifier of the last synchronized newly created post.</summary>
        [JsonPropertyName("last_post_create_id")]
        public string LastPostCreateId { get; set; } = string.Empty;

        /// <summary>Latest membership synchronization time in Unix milliseconds.</summary>
        [JsonPropertyName("last_members_sync_at")]
        public long LastMembersSyncAt { get; set; }
    }
}
