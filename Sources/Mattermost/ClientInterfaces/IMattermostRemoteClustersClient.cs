using Mattermost.Models;
using Mattermost.Models.Federation;
using System.Collections.Generic;
using System.IO;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Secure connections between Mattermost servers. Administration and peer protocol calls use different credentials.</summary>
    public interface IMattermostRemoteClustersClient
    {
        /// <summary>List remote cluster metadata. The server omits connection tokens.</summary>
        Task<IReadOnlyList<RemoteCluster>> GetRemoteClustersAsync(int page = 0, int perPage = 60, RemoteClusterQuery? query = null,
            CancellationToken cancellationToken = default);

        /// <summary>Get the administrative metadata for a remote cluster, including a soft-deleted connection if it still exists.</summary>
        Task<RemoteCluster> GetRemoteClusterAsync(string remoteId, CancellationToken cancellationToken = default);

        /// <summary>Create a pending connection and get an encrypted invitation. A null or empty password lets the server generate one.</summary>
        Task<RemoteClusterInvitation> CreateRemoteClusterAsync(string name, string defaultTeamId, string? displayName = null,
            string? password = null, CancellationToken cancellationToken = default);

        /// <summary>Generate an encrypted invitation for a connection that has not been accepted yet.</summary>
        Task<string> GenerateRemoteClusterInviteAsync(string remoteId, string password, CancellationToken cancellationToken = default);

        /// <summary>Accept an invitation on the receiving server. The servers complete the confirmation handshake.</summary>
        Task<RemoteCluster> AcceptRemoteClusterInviteAsync(string invite, string password, string name, string defaultTeamId,
            string? displayName = null, CancellationToken cancellationToken = default);

        /// <summary>Update the connection's display name or default team. Null properties are omitted.</summary>
        Task<RemoteCluster> PatchRemoteClusterAsync(string remoteId, string? displayName = null, string? defaultTeamId = null,
            CancellationToken cancellationToken = default);

        /// <summary>Delete a secure connection on the current server.</summary>
        Task DeleteRemoteClusterAsync(string remoteId, CancellationToken cancellationToken = default);

        /// <summary>Send a peer heartbeat using credentials issued for the secure connection.</summary>
        Task<RemoteClusterPing> PingRemoteClusterAsync(RemoteClusterCredentials credentials, CancellationToken cancellationToken = default);

        /// <summary>Send a native federation message to the peer. Inspect its protocol status as well as the HTTP outcome.</summary>
        Task<RemoteClusterMessageResponse> SendRemoteClusterMessageAsync(RemoteClusterCredentials credentials, RemoteClusterMessage message,
            CancellationToken cancellationToken = default);

        /// <summary>Send the receiving server's native confirmation payload to the inviting peer.</summary>
        /// <remarks>This is a protocol operation. Use AcceptRemoteClusterInviteAsync to accept an invitation as an administrator.</remarks>
        Task ConfirmRemoteClusterInviteAsync(RemoteClusterCredentials credentials, JsonElement confirmation,
            CancellationToken cancellationToken = default);

        /// <summary>Upload data to an existing peer upload session. Returns null while the upload is incomplete. Disposes the supplied stream.</summary>
        Task<FileDetails?> UploadRemoteClusterDataAsync(RemoteClusterCredentials credentials, string uploadId, Stream data,
            CancellationToken cancellationToken = default);

        /// <summary>Set the image for a user managed by the authenticated peer. Disposes the supplied stream.</summary>
        Task SetRemoteClusterProfileImageAsync(RemoteClusterCredentials credentials, string userId, string fileName, Stream image,
            CancellationToken cancellationToken = default);
    }
}
