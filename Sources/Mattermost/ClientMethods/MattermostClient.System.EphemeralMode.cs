using Mattermost.Constants;
using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task ReportEphemeralCleanupAsync(long? postsDeleted = null, long? playbookRunsDeleted = null,
            long? cleanupAt = null, string? errorReason = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (errorReason is null)
            {
                if (!postsDeleted.HasValue)
                {
                    throw new ArgumentNullException(nameof(postsDeleted));
                }
                if (!playbookRunsDeleted.HasValue)
                {
                    throw new ArgumentNullException(nameof(playbookRunsDeleted));
                }
            }
            return SendRequestAsync(HttpMethod.Post, Routes.EphemeralMode + "/cleanup",
                new { posts_deleted = postsDeleted, playbook_runs_deleted = playbookRunsDeleted, cleanup_at = cleanupAt, error_reason = errorReason },
                cancellationToken);
        }

        /// <inheritdoc />
        public Task ReportEphemeralOfflinePurgeAsync(long? offlineTimeMinutes = null, long? purgeAt = null,
            string? errorReason = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (errorReason is null && !offlineTimeMinutes.HasValue)
            {
                throw new ArgumentNullException(nameof(offlineTimeMinutes));
            }
            return SendRequestAsync(HttpMethod.Post, Routes.EphemeralMode + "/purge",
                new { offline_time_minutes = offlineTimeMinutes, purge_at = purgeAt, error_reason = errorReason }, cancellationToken);
        }

        /// <inheritdoc />
        public Task ReportEphemeralSessionWipeAsync(string signature, long? wipeAt = null,
            string? errorReason = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(signature))
            {
                throw new ArgumentException("The notification signature is required.", nameof(signature));
            }
            return SendUnauthenticatedRequestAsync(HttpMethod.Post, Routes.EphemeralMode + "/wipe",
                new { signature, wipe_at = wipeAt, error_reason = errorReason }, cancellationToken);
        }
    }
}
