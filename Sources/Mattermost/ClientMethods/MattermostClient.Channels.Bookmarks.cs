using Mattermost.Constants;
using Mattermost.Models.Channels;
using Mattermost.Models.Responses;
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
        public Task<IList<ChannelBookmark>> GetChannelBookmarksAsync(string channelId, long? bookmarksSince = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelBookmarksRoute(channelId);
            if (bookmarksSince is long since)
            {
                if (since < 0) { throw new ArgumentOutOfRangeException(nameof(bookmarksSince)); }
                route += "?bookmarks_since=" + since.ToString(CultureInfo.InvariantCulture);
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ChannelBookmark>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<ChannelBookmark>());
        }

        /// <inheritdoc />
        public Task<ChannelBookmark> CreateChannelBookmarkAsync(string channelId, ChannelBookmark bookmark,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelBookmarksRoute(channelId);
            if (bookmark is null) { throw new ArgumentNullException(nameof(bookmark)); }
            if (string.IsNullOrWhiteSpace(bookmark.DisplayName) || string.IsNullOrWhiteSpace(bookmark.Type))
            {
                throw new ArgumentException("A bookmark display name and type are required.", nameof(bookmark));
            }
            cancellationToken.ThrowIfCancellationRequested();
            var body = new
            {
                display_name = bookmark.DisplayName,
                type = bookmark.Type,
                file_id = bookmark.FileId,
                link_url = bookmark.LinkUrl,
                image_url = bookmark.ImageUrl,
                emoji = bookmark.Emoji
            };
            return SendRequestAsync<ChannelBookmark>(HttpMethod.Post, route, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<UpdateChannelBookmarkResponse> UpdateChannelBookmarkAsync(string channelId, string bookmarkId,
            ChannelBookmarkPatch patch, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelBookmarkRoute(channelId, bookmarkId);
            if (patch is null) { throw new ArgumentNullException(nameof(patch)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<UpdateChannelBookmarkResponse>(new HttpMethod("PATCH"), route,
                JsonSerializer.SerializeToElement(patch), cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<ChannelBookmark>> ReorderChannelBookmarkAsync(string channelId, string bookmarkId, long sortOrder,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelBookmarkRoute(channelId, bookmarkId) + "/sort_order";
            if (sortOrder < 0) { throw new ArgumentOutOfRangeException(nameof(sortOrder)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ChannelBookmark>>(HttpMethod.Post, route, sortOrder, cancellationToken,
                nullResultFactory: () => new List<ChannelBookmark>());
        }

        /// <inheritdoc />
        public Task<ChannelBookmark> DeleteChannelBookmarkAsync(string channelId, string bookmarkId,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = ChannelBookmarkRoute(channelId, bookmarkId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelBookmark>(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        private static string ChannelBookmarksRoute(string channelId)
        {
            return Routes.Channels + "/" + EscapeReadIdentifier(channelId, nameof(channelId)) + "/bookmarks";
        }

        private static string ChannelBookmarkRoute(string channelId, string bookmarkId)
        {
            return ChannelBookmarksRoute(channelId) + "/" + EscapeReadIdentifier(bookmarkId, nameof(bookmarkId));
        }
    }
}
