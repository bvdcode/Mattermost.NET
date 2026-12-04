using Mattermost.Constants;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task TriggerNotifyAdminPostsAsync(bool trialNotification = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Post, Routes.Users + "/trigger-notify-admin-posts",
                new { trial_notification = trialNotification }, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<long> RevokeNonCompliantUserAccessTokensAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.UserAccessTokens + "/non_compliant/revoke",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            if (response.ValueKind != JsonValueKind.Object || !response.TryGetProperty("count", out JsonElement count)
                || count.ValueKind != JsonValueKind.Number || !count.TryGetInt64(out long value))
            {
                throw new JsonException("Invalid revoked token count response.");
            }
            return value;
        }

        /// <inheritdoc />
        public Task RevokeSessionsFromAllUsersAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Post, Routes.Users + "/sessions/revoke/all", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task PermanentlyDeleteAllUsersAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendUnauthenticatedRequestAsync(HttpMethod.Delete, Routes.Users, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task MigrateAuthToLdapAsync(string from, string matchField, bool force = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(from, nameof(from));
            ThrowIfWhiteSpace(matchField, nameof(matchField));
            return SendRequestAsync(HttpMethod.Post, Routes.Users + "/migrate_auth/ldap",
                new { from = from.Trim(), match_field = matchField.Trim(), force }, cancellationToken);
        }

        /// <inheritdoc />
        public Task MigrateAuthToSamlAsync(string from, IReadOnlyDictionary<string, string> matches, bool auto = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(from, nameof(from));
            if (matches is null)
            {
                throw new ArgumentNullException(nameof(matches));
            }
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, string> snapshot = new Dictionary<string, string>(StringComparer.Ordinal);
            foreach (KeyValuePair<string, string> match in matches)
            {
                if (string.IsNullOrWhiteSpace(match.Key) || string.IsNullOrWhiteSpace(match.Value))
                {
                    throw new ArgumentException("Account mappings require nonblank keys and values.", nameof(matches));
                }
                snapshot.Add(match.Key, match.Value);
            }
            return SendRequestAsync(HttpMethod.Post, Routes.Users + "/migrate_auth/saml",
                new { from = from.Trim(), matches = snapshot, auto }, cancellationToken);
        }
    }
}
