using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Federation;
using System.Collections.Generic;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<IList<SharedChannel>> GetSharedChannelsAsync(string teamId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.SharedChannels + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "?" + QueryHelpers.BuildPagedQuery(page, perPage);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<SharedChannel>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<SharedChannel>());
        }

        /// <inheritdoc />
        public Task<RemoteClusterInfo> GetRemoteClusterInfoAsync(string remoteId, bool includeDeleted = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.SharedChannels + "/remote_info/" + EscapeReadIdentifier(remoteId, nameof(remoteId));
            if (includeDeleted) { route += "?include_deleted=true"; }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<RemoteClusterInfo>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<RemoteClusterInfo>> GetSharedChannelRemotesAsync(string channelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.SharedChannels + "/" + EscapeReadIdentifier(channelId, nameof(channelId)) + "/remotes";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<RemoteClusterInfo>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<RemoteClusterInfo>());
        }

        /// <inheritdoc />
        public Task<IList<SharedChannelRemote>> GetSharedChannelRemotesByRemoteClusterAsync(string remoteId, int page = 0, int perPage = 60,
            bool includeUnconfirmed = false, bool excludeConfirmed = false, bool excludeHome = false, bool excludeRemote = false,
            bool includeDeleted = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RemoteClusterRoute(remoteId) + "/sharedchannelremotes?" + QueryHelpers.BuildPagedQuery(page, perPage);
            if (includeUnconfirmed) { route += "&include_unconfirmed=true"; }
            if (excludeConfirmed) { route += "&exclude_confirmed=true"; }
            if (excludeHome) { route += "&exclude_home=true"; }
            if (excludeRemote) { route += "&exclude_remote=true"; }
            if (includeDeleted) { route += "&include_deleted=true"; }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<SharedChannelRemote>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<SharedChannelRemote>());
        }

        /// <inheritdoc />
        public Task InviteRemoteClusterToChannelAsync(string remoteId, string channelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RemoteClusterChannelRoute(remoteId, channelId) + "/invite";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<bool> UninviteRemoteClusterFromChannelAsync(string remoteId, string channelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = RemoteClusterChannelRoute(remoteId, channelId) + "/uninvite";
            cancellationToken.ThrowIfCancellationRequested();
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route,
                cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string content = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, content, HttpMethod.Post, route);
            }
            return response.StatusCode != HttpStatusCode.NoContent;
        }

        private static string RemoteClusterRoute(string remoteId)
        {
            return Routes.RemoteClusters + "/" + EscapeReadIdentifier(remoteId, nameof(remoteId));
        }

        private static string RemoteClusterChannelRoute(string remoteId, string channelId)
        {
            return RemoteClusterRoute(remoteId) + "/channels/" + EscapeReadIdentifier(channelId, nameof(channelId));
        }
    }
}
