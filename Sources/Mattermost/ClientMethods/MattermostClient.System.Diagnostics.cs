using Mattermost.Constants;
using Mattermost.Models;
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
        public Task<IReadOnlyList<ClusterNodeStatus>> GetClusterStatusAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<ClusterNodeStatus>>(HttpMethod.Get, Routes.ClusterStatus,
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<ClusterNodeStatus>());
        }

        /// <inheritdoc />
        public Task<byte[]> DownloadSupportPacketAsync(bool includeServerLogs = true, IReadOnlyCollection<string>? pluginIds = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.System + "/support_packet?basic_server_logs=" + (includeServerLogs ? "true" : "false");
            if (pluginIds is object)
            {
                foreach (string pluginId in pluginIds)
                {
                    ThrowIfWhiteSpace(pluginId, nameof(pluginIds));
                    route += "&plugin_packets=" + Uri.EscapeDataString(pluginId.Trim());
                }
            }
            return GetBinaryContentAsync(route, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<DatabaseIntegrityResult>> CheckDatabaseIntegrityAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<DatabaseIntegrityResult>>(HttpMethod.Post, Routes.DatabaseIntegrity,
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<DatabaseIntegrityResult>(), requiresAuthorization: false);
        }
    }
}
