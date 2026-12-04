using Mattermost.Constants;
using Mattermost.Models;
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
        public Task<IReadOnlyList<AllowedIpRange>> GetIpFiltersAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<IReadOnlyList<AllowedIpRange>>(HttpMethod.Get, Routes.IpFiltering,
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<AllowedIpRange>());
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<AllowedIpRange>> ApplyIpFiltersAsync(IReadOnlyCollection<AllowedIpRange> ranges,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (ranges is null)
            {
                throw new ArgumentNullException(nameof(ranges));
            }
            return SendRequestAsync<IReadOnlyList<AllowedIpRange>>(HttpMethod.Post, Routes.IpFiltering,
                JsonSerializer.SerializeToElement(ranges), cancellationToken, nullResultFactory: () => Array.Empty<AllowedIpRange>());
        }

        /// <inheritdoc />
        public async Task<string> GetMyIpAddressAsync(CancellationToken cancellationToken = default)
        {
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Get, Routes.IpFiltering + "/my_ip",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return response.GetProperty("ip").GetString() ?? throw new JsonException("Mattermost did not return an IP address.");
        }
    }
}
