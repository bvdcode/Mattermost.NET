using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Channels;
using Mattermost.Models.Responses;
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
        public async Task<ChannelViewPage> GetChannelViewsAsync(string channelId, int page = 0, int perPage = 60,
            bool includeTotalCount = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewsRoute(channelId) + "?" + QueryHelpers.BuildPagedQuery(page, perPage);
            cancellationToken.ThrowIfCancellationRequested();
            if (includeTotalCount)
            {
                return await SendRequestAsync<ChannelViewPage>(HttpMethod.Get, route + "&include_total_count=true",
                    cancellationToken: cancellationToken).ConfigureAwait(false);
            }
            IList<ChannelView> views = await SendRequestAsync<IList<ChannelView>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<ChannelView>()).ConfigureAwait(false);
            return new ChannelViewPage { Views = views };
        }

        /// <inheritdoc />
        public Task<ChannelView> GetChannelViewAsync(string channelId, string viewId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewRoute(channelId, viewId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelView>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelView> CreateChannelViewAsync(string channelId, ChannelView view, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewsRoute(channelId);
            if (view is null) { throw new ArgumentNullException(nameof(view)); }
            if (string.IsNullOrWhiteSpace(view.Title) || string.IsNullOrWhiteSpace(view.Type))
            {
                throw new ArgumentException("A view title and type are required.", nameof(view));
            }
            cancellationToken.ThrowIfCancellationRequested();
            JsonElement body = JsonSerializer.SerializeToElement(new
            {
                title = view.Title, type = view.Type, description = view.Description, sort_order = view.SortOrder, props = view.Props
            });
            return SendRequestAsync<ChannelView>(HttpMethod.Post, route, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelView> PatchChannelViewAsync(string channelId, string viewId, ChannelViewPatch patch,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewRoute(channelId, viewId);
            if (patch is null) { throw new ArgumentNullException(nameof(patch)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelView>(new HttpMethod("PATCH"), route, JsonSerializer.SerializeToElement(patch), cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteChannelViewAsync(string channelId, string viewId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewRoute(channelId, viewId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<ChannelView>> ReorderChannelViewAsync(string channelId, string viewId, long sortOrder,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewRoute(channelId, viewId) + "/sort_order";
            if (sortOrder < 0) { throw new ArgumentOutOfRangeException(nameof(sortOrder)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ChannelView>>(HttpMethod.Post, route, sortOrder, cancellationToken,
                nullResultFactory: () => new List<ChannelView>());
        }

        /// <inheritdoc />
        public Task<ChannelViewPostsResponse> GetPostsForChannelViewAsync(string channelId, string viewId, int page = 0, int perPage = 60,
            string? propertyGroup = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelViewRoute(channelId, viewId) + "/posts?" + QueryHelpers.BuildPagedQuery(page, perPage);
            if (propertyGroup is string group)
            {
                route += "&propertyGroup=" + EscapeReadIdentifier(group, nameof(propertyGroup));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelViewPostsResponse>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        private static string ChannelViewsRoute(string channelId)
        {
            return Routes.Channels + "/" + EscapeReadIdentifier(channelId, nameof(channelId)) + "/views";
        }

        private static string ChannelViewRoute(string channelId, string viewId)
        {
            return ChannelViewsRoute(channelId) + "/" + EscapeReadIdentifier(viewId, nameof(viewId));
        }
    }
}
