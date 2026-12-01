using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Groups;
using Mattermost.Models.Ldap;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string LdapGroups = Routes.Ldap + "/groups";

        /// <inheritdoc />
        public Task<LdapGroupPage> GetLdapGroupsAsync(int page = 0, int perPage = 60, string? query = null, bool? isLinked = null,
            bool? isConfigured = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = LdapGroups + "?" + QueryHelpers.BuildPagedQuery(page, perPage);
            if (query is string term) { route += "&q=" + Uri.EscapeDataString(term.Trim()); }
            if (isLinked is bool linked) { route += "&is_linked=" + linked.ToString().ToLowerInvariant(); }
            if (isConfigured is bool configured) { route += "&is_configured=" + configured.ToString().ToLowerInvariant(); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<LdapGroupPage>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<Group> LinkLdapGroupAsync(string remoteId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = LdapGroupLinkRoute(remoteId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<Group>(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task UnlinkLdapGroupAsync(string remoteId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = LdapGroupLinkRoute(remoteId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task CreateLdapGroupSyncMembershipsAsync(string userId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Ldap + "/users/" + EscapeReadIdentifier(userId, nameof(userId)) + "/group_sync_memberships";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }

        private static string LdapGroupLinkRoute(string remoteId)
        {
            return LdapGroups + "/" + EscapeReadIdentifier(remoteId, nameof(remoteId)) + "/link";
        }
    }
}
