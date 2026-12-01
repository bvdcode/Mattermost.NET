using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.Health;
using System;
using System.Net.Http;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<HealthFindingList> GetHealthFindingsAsync(HealthFindingMuteFilter muted = HealthFindingMuteFilter.Unmuted,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string query = muted switch
            {
                HealthFindingMuteFilter.Unmuted => string.Empty,
                HealthFindingMuteFilter.All => "?muted=included",
                HealthFindingMuteFilter.Muted => "?muted=only",
                _ => throw new ArgumentOutOfRangeException(nameof(muted))
            };
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<HealthFindingList>(HttpMethod.Get, Routes.HealthFindings + query, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task MuteHealthFindingAsync(string fingerprint, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = GetHealthFindingMuteRoute(fingerprint);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task UnmuteHealthFindingAsync(string fingerprint, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = GetHealthFindingMuteRoute(fingerprint);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        private static string GetHealthFindingMuteRoute(string fingerprint)
        {
            string identifier = EscapeReadIdentifier(fingerprint, nameof(fingerprint));
            if (!Regex.IsMatch(identifier, @"\A[0-9a-f]{32}\z"))
            {
                throw new ArgumentException("A fingerprint must contain 32 lowercase hexadecimal characters.", nameof(fingerprint));
            }
            return Routes.HealthFindings + "/" + identifier + "/mute";
        }
    }
}
