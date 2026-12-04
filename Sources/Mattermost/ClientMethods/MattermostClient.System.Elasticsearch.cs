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
        public Task TestElasticsearchAsync(IDictionary<string, JsonElement>? configuration = null, CancellationToken cancellationToken = default)
        {
            return TestServerConnectionAsync(Routes.Elasticsearch + "/test", configuration, cancellationToken);
        }

        /// <inheritdoc />
        public Task PurgeElasticsearchIndexesAsync(IReadOnlyCollection<string>? indexes, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Elasticsearch + "/purge_indexes";
            if (indexes is object)
            {
                List<string> names = PrepareStringBatch(indexes, nameof(indexes));
                string[] filters = new string[names.Count];
                for (int index = 0; index < names.Count; index++)
                {
                    filters[index] = "index=" + Uri.EscapeDataString(names[index]);
                }
                route += "?" + string.Join("&", filters);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, route, cancellationToken: cancellationToken);
        }
    }
}
