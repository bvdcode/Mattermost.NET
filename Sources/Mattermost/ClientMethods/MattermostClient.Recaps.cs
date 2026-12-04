using Mattermost.Constants;
using Mattermost.Models.Recaps;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<Recap> CreateRecapAsync(string title, IReadOnlyCollection<string> channelIds, string agentId,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(title, nameof(title));
            ThrowIfWhiteSpace(agentId, nameof(agentId));
            if (channelIds is null)
            {
                throw new ArgumentNullException(nameof(channelIds));
            }
            if (channelIds.Count == 0)
            {
                throw new ArgumentException("At least one channel is required.", nameof(channelIds));
            }
            return SendRequestAsync<Recap>(HttpMethod.Post, Routes.Recaps,
                new { title, channel_ids = CopyRecapChannelIds(channelIds), agent_id = agentId.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IReadOnlyList<Recap>> GetRecapsAsync(int page = 0, int perPage = 60, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<IReadOnlyList<Recap>>(HttpMethod.Get, Routes.Recaps + RecapPageQuery(page, perPage),
                cancellationToken: cancellationToken, nullResultFactory: () => Array.Empty<Recap>());
        }

        /// <inheritdoc />
        public Task<Recap> GetRecapAsync(string recapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<Recap>(HttpMethod.Get, RecapRoute(recapId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RecapLimitStatus> GetRecapLimitStatusAsync(CancellationToken cancellationToken = default)
        {
            return SendRequestAsync<RecapLimitStatus>(HttpMethod.Get, Routes.Recaps + "/limit_status", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<Recap> MarkRecapAsReadAsync(string recapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<Recap>(HttpMethod.Post, RecapRoute(recapId) + "/read", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<IReadOnlyList<string>> MarkRecapsAsViewedAsync(CancellationToken cancellationToken = default)
        {
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.Recaps + "/mark_viewed",
                cancellationToken: cancellationToken).ConfigureAwait(false);
            return response.GetProperty("recap_ids").Deserialize<string[]>() ?? Array.Empty<string>();
        }

        /// <inheritdoc />
        public Task<Recap> RegenerateRecapAsync(string recapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<Recap>(HttpMethod.Post, RecapRoute(recapId) + "/regenerate", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteRecapAsync(string recapId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, RecapRoute(recapId), cancellationToken: cancellationToken);
        }

        private static string RecapRoute(string recapId)
        {
            return Routes.Recaps + "/" + EscapeReadIdentifier(recapId, nameof(recapId));
        }

        private static string RecapPageQuery(int page, int perPage)
        {
            if (page < 0)
            {
                throw new ArgumentOutOfRangeException(nameof(page));
            }
            if (perPage <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(perPage));
            }
            return "?page=" + page.ToString(CultureInfo.InvariantCulture) + "&per_page=" + perPage.ToString(CultureInfo.InvariantCulture);
        }

        private static string[] CopyRecapChannelIds(IReadOnlyCollection<string> channelIds)
        {
            List<string> ids = new List<string>(channelIds.Count);
            foreach (string channelId in channelIds)
            {
                ThrowIfWhiteSpace(channelId, nameof(channelIds));
                ids.Add(channelId.Trim());
            }
            return ids.ToArray();
        }
    }
}
