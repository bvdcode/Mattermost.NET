using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Channels;
using Mattermost.Models.Users;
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
        public Task<IList<ChannelMemberCountByGroup>> GetChannelMemberCountsByGroupAsync(string channelId, bool includeTimezones = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelAdministrationRoute(channelId) + "/member_counts_by_group";
            if (includeTimezones) { route += "?include_timezones=true"; }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ChannelMemberCountByGroup>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<ChannelMemberCountByGroup>());
        }

        /// <inheritdoc />
        public Task<UsersWithGroupsPage> GetChannelMembersOutsideGroupsAsync(string channelId, IReadOnlyCollection<string> groupIds,
            int page = 0, int perPage = 60, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetMembersOutsideGroupsAsync(ChannelAdministrationRoute(channelId), groupIds, page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public Task<UsersWithGroupsPage> GetTeamMembersOutsideGroupsAsync(string teamId, IReadOnlyCollection<string> groupIds,
            int page = 0, int perPage = 60, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId));
            return GetMembersOutsideGroupsAsync(route, groupIds, page, perPage, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<ChannelModeration>> GetChannelModerationsAsync(string channelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelAdministrationRoute(channelId) + "/moderations";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ChannelModeration>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<ChannelModeration>());
        }

        /// <inheritdoc />
        public Task<IList<ChannelModeration>> PatchChannelModerationsAsync(string channelId, IReadOnlyCollection<ChannelModerationPatch> patches,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelAdministrationRoute(channelId) + "/moderations/patch";
            if (patches is null) { throw new ArgumentNullException(nameof(patches)); }
            cancellationToken.ThrowIfCancellationRequested();
            List<object> changes = new List<object>(patches.Count);
            foreach (ChannelModerationPatch patch in patches)
            {
                if (patch is null || string.IsNullOrWhiteSpace(patch.Name) || (!patch.Guests.HasValue && !patch.Members.HasValue))
                {
                    throw new ArgumentException("Each moderation patch must specify a permission name and at least one role.", nameof(patches));
                }
                Dictionary<string, bool> roles = new Dictionary<string, bool>();
                if (patch.Guests is bool guests) { roles.Add("guests", guests); }
                if (patch.Members is bool members) { roles.Add("members", members); }
                changes.Add(new { name = patch.Name.Trim(), roles });
            }
            return SendRequestAsync<IList<ChannelModeration>>(HttpMethod.Put, route, changes, cancellationToken,
                nullResultFactory: () => new List<ChannelModeration>());
        }

        /// <inheritdoc />
        public Task<IDictionary<string, string>> GetTeamManagedChannelCategoriesAsync(string teamId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/channels/managed_categories";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IDictionary<string, string>>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task SetChannelMemberAutoTranslationDisabledAsync(string channelId, string userId, bool disabled,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelAdministrationRoute(channelId) + "/members/" + EscapeReadIdentifier(userId, nameof(userId)) + "/autotranslation";
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Put, route, new { autotranslation_disabled = disabled }, cancellationToken);
        }

        private static string ChannelAdministrationRoute(string channelId)
        {
            return Routes.Channels + "/" + EscapeReadIdentifier(channelId, nameof(channelId));
        }

        private Task<UsersWithGroupsPage> GetMembersOutsideGroupsAsync(string route, IReadOnlyCollection<string> groupIds, int page, int perPage,
            CancellationToken cancellationToken)
        {
            if (groupIds is null) { throw new ArgumentNullException(nameof(groupIds)); }
            cancellationToken.ThrowIfCancellationRequested();
            List<string> ids = new List<string>(groupIds.Count);
            foreach (string id in groupIds)
            {
                if (string.IsNullOrWhiteSpace(id) || id.Contains(","))
                {
                    throw new ArgumentException("Supply group identifiers individually, without commas.", nameof(groupIds));
                }
                ids.Add(id.Trim());
            }
            if (ids.Count == 0) { throw new ArgumentException("At least one group identifier is required.", nameof(groupIds)); }
            route += "/members_minus_group_members?" + QueryHelpers.BuildPagedQuery(page, perPage)
                + "&group_ids=" + Uri.EscapeDataString(string.Join(",", ids));
            return SendRequestAsync<UsersWithGroupsPage>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }
    }
}
