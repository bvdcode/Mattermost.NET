using Mattermost.Constants;
using Mattermost.Models.Teams;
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
        public Task InviteUsersToTeamAsync(string teamId, IEnumerable<string> emails, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/invite/email";
            List<string> values = PrepareStringBatch(emails, nameof(emails));
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, route, new { emails = values }, cancellationToken);
        }

        /// <inheritdoc />
        public Task InviteGuestsToTeamAsync(string teamId, IEnumerable<string> emails, IEnumerable<string> channelIds,
            string? message = null, bool guestMagicLink = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = BuildGuestInvitationRoute(teamId, guestMagicLink, graceful: false);
            Dictionary<string, object> body = BuildGuestInvitationBody(emails, channelIds, message);
            return SendRequestAsync(HttpMethod.Post, route, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<EmailInvitationResult>> InviteGuestsToTeamWithResultsAsync(string teamId, IEnumerable<string> emails,
            IEnumerable<string> channelIds, string? message = null, bool guestMagicLink = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = BuildGuestInvitationRoute(teamId, guestMagicLink, graceful: true);
            Dictionary<string, object> body = BuildGuestInvitationBody(emails, channelIds, message);
            return SendRequestAsync<IReadOnlyList<EmailInvitationResult>>(HttpMethod.Post, route, body, cancellationToken,
                nullResultFactory: () => Array.Empty<EmailInvitationResult>());
        }

        /// <inheritdoc />
        public Task InvalidateEmailInvitationsAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, Routes.Teams + "/invites/email", cancellationToken: cancellationToken);
        }

        private static string BuildGuestInvitationRoute(string teamId, bool guestMagicLink, bool graceful)
        {
            string route = Routes.Teams + "/" + EscapeReadIdentifier(teamId, nameof(teamId)) + "/invite-guests/email";
            List<string> options = new List<string>();
            if (graceful)
            {
                options.Add("graceful=true");
            }
            if (guestMagicLink)
            {
                options.Add("guest_magic_link=true");
            }
            return options.Count == 0 ? route : route + "?" + string.Join("&", options);
        }

        private static Dictionary<string, object> BuildGuestInvitationBody(IEnumerable<string> emails, IEnumerable<string> channelIds,
            string? message)
        {
            Dictionary<string, object> body = new Dictionary<string, object>
            {
                ["emails"] = PrepareStringBatch(emails, nameof(emails)),
                ["channels"] = PrepareStringBatch(channelIds, nameof(channelIds))
            };
            if (message is string customMessage)
            {
                body.Add("message", customMessage.Trim());
            }
            return body;
        }
    }
}
