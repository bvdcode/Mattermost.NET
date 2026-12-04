using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Federation;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<IReadOnlyList<RemoteCluster>> GetRemoteClustersAsync(int page = 0, int perPage = 60, RemoteClusterQuery? query = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.RemoteClusters + "?" + QueryHelpers.BuildPagedQuery(page, perPage);
            if (query is object)
            {
                if (query.OnlyPlugins && query.ExcludePlugins)
                {
                    throw new ArgumentException("OnlyPlugins and ExcludePlugins cannot both be true.", nameof(query));
                }
                AppendRemoteClusterFilter(ref route, "in_channel", query.InChannelId);
                AppendRemoteClusterFilter(ref route, "not_in_channel", query.NotInChannelId);
                AppendRemoteClusterFilter(ref route, "topic", query.Topic);
                AppendRemoteClusterFilter(ref route, "creator_id", query.CreatorId);
                AppendRemoteClusterFilter(ref route, "plugin_id", query.PluginId);
                if (query.ExcludeOffline) { route += "&exclude_offline=true"; }
                if (query.OnlyConfirmed) { route += "&only_confirmed=true"; }
                if (query.OnlyPlugins) { route += "&only_plugins=true"; }
                if (query.ExcludePlugins) { route += "&exclude_plugins=true"; }
                if (query.IncludeDeleted) { route += "&include_deleted=true"; }
            }
            return SendRequestAsync<IReadOnlyList<RemoteCluster>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => Array.Empty<RemoteCluster>());
        }

        /// <inheritdoc />
        public Task<RemoteCluster> GetRemoteClusterAsync(string remoteId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<RemoteCluster>(HttpMethod.Get, RemoteClusterRoute(remoteId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RemoteClusterInvitation> CreateRemoteClusterAsync(string name, string defaultTeamId, string? displayName = null,
            string? password = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(name, nameof(name));
            ThrowIfWhiteSpace(defaultTeamId, nameof(defaultTeamId));
            return SendRequestAsync<RemoteClusterInvitation>(HttpMethod.Post, Routes.RemoteClusters,
                new { name = name.Trim(), default_team_id = defaultTeamId.Trim(), display_name = displayName, password }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<string> GenerateRemoteClusterInviteAsync(string remoteId, string password, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ValidateInvitePassword(password);
            return SendRequestAsync<string>(HttpMethod.Post, RemoteClusterRoute(remoteId) + "/generate_invite", new { password },
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<RemoteCluster> AcceptRemoteClusterInviteAsync(string invite, string password, string name, string defaultTeamId,
            string? displayName = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(invite, nameof(invite));
            ValidateInvitePassword(password);
            ThrowIfWhiteSpace(name, nameof(name));
            ThrowIfWhiteSpace(defaultTeamId, nameof(defaultTeamId));
            return SendRequestAsync<RemoteCluster>(HttpMethod.Post, Routes.RemoteClusters + "/accept_invite",
                new { invite, password, name = name.Trim(), default_team_id = defaultTeamId.Trim(), display_name = displayName },
                cancellationToken);
        }

        /// <inheritdoc />
        public Task<RemoteCluster> PatchRemoteClusterAsync(string remoteId, string? displayName = null, string? defaultTeamId = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            Dictionary<string, string> patch = new Dictionary<string, string>();
            if (displayName is object)
            {
                patch.Add("display_name", displayName);
            }
            if (defaultTeamId is object)
            {
                patch.Add("default_team_id", defaultTeamId.Trim());
            }
            return SendRequestAsync<RemoteCluster>(new HttpMethod("PATCH"), RemoteClusterRoute(remoteId), patch, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteRemoteClusterAsync(string remoteId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, RemoteClusterRoute(remoteId), cancellationToken: cancellationToken);
        }

        private static void AppendRemoteClusterFilter(ref string route, string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value))
            {
                route += "&" + key + "=" + Uri.EscapeDataString(value!.Trim());
            }
        }

        private static void ValidateInvitePassword(string password)
        {
            if (string.IsNullOrEmpty(password))
            {
                throw new ArgumentException("The invitation password is required.", nameof(password));
            }
        }
    }
}
