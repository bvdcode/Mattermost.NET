using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Helpers;
using Mattermost.Models;
using Mattermost.Models.Posts;
using Mattermost.Models.Responses;
using System;
using System.Collections.Generic;
using System.Globalization;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <summary>
        /// Send message to specified channel identifier.
        /// </summary>
        /// <param name="channelId"> Channel identifier. </param>
        /// <param name="message"> Message text (Markdown supported). </param>
        /// <param name="replyToPostId"> Reply to post (optional) </param>
        /// <param name="priority"> Set message priority </param>
        /// <param name="files"> Attach files to post. </param>
        /// <param name="rawProps"> A general JSON property bag to attach to the post. </param>
        /// <param name="requestedAck"> Request acknowledgement from recipients. </param>
        /// <param name="persistentNotifications"> Send persistent notifications until acknowledgement. Urgent posts only. </param>
        /// <returns> Created post. </returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when message length exceed maximum limit of characters, see <see cref="MattermostApiLimits.MaxPostMessageLength"/>.</exception>
        public Task<Post> CreatePostWithRawPropsAsync(string channelId, string message = "",
            string replyToPostId = "", MessagePriority priority = MessagePriority.Empty,
            IEnumerable<string>? files = null, IDictionary<string, object>? rawProps = null,
            bool requestedAck = false, bool persistentNotifications = false)
        {
            CheckDisposed();
            ValidatePostMessageLength(message, nameof(message));

            Dictionary<string, object> metadata = BuildPostMetadata(
                priority,
                requestedAck,
                persistentNotifications);

            object body = new
            {
                message,
                channel_id = channelId,
                root_id = replyToPostId,
                metadata,
                file_ids = files,
                props = rawProps
            };
            return SendRequestAsync<Post>(HttpMethod.Post, Routes.Posts, body);
        }

        /// <summary>
        /// Send message to specified channel identifier.
        /// </summary>
        /// <param name="channelId"> Channel identifier. </param>
        /// <param name="message"> Message text (Markdown supported). </param>
        /// <param name="replyToPostId"> Reply to post (optional) </param>
        /// <param name="priority"> Set message priority </param>
        /// <param name="files"> Attach files to post. </param>
        /// <param name="props"> Props object to attach to the post. </param>
        /// <param name="requestedAck"> Request acknowledgement from recipients. </param>
        /// <param name="persistentNotifications"> Send persistent notifications until acknowledgement. Urgent posts only. </param>
        /// <returns> Created post. </returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when message length exceed maximum limit of characters, see <see cref="MattermostApiLimits.MaxPostMessageLength"/>.</exception>
        public Task<Post> CreatePostAsync(string channelId, string message = "",
            string replyToPostId = "", MessagePriority priority = MessagePriority.Empty,
            IEnumerable<string>? files = null, PostProps? props = null,
            bool requestedAck = false, bool persistentNotifications = false)
        {
            CheckDisposed();
            ValidatePostMessageLength(message, nameof(message));

            Dictionary<string, object> metadata = BuildPostMetadata(
                priority,
                requestedAck,
                persistentNotifications);

            object body = new
            {
                message,
                channel_id = channelId,
                root_id = replyToPostId,
                metadata,
                file_ids = files,
                props
            };
            return SendRequestAsync<Post>(HttpMethod.Post, Routes.Posts, body);
        }

        private static Dictionary<string, object> BuildPostMetadata(
            MessagePriority priority,
            bool requestedAck,
            bool persistentNotifications)
        {
            if (priority == MessagePriority.Empty)
            {
                if (requestedAck)
                {
                    throw new ArgumentException(
                        "Acknowledgement can only be requested for important or urgent posts.",
                        nameof(requestedAck));
                }
                if (persistentNotifications)
                {
                    throw new ArgumentException(
                        "Persistent notifications can only be enabled for urgent posts.",
                        nameof(persistentNotifications));
                }
                return new Dictionary<string, object>();
            }

            if (persistentNotifications && priority != MessagePriority.Urgent)
            {
                throw new ArgumentException(
                    "Persistent notifications can only be enabled for urgent posts.",
                    nameof(persistentNotifications));
            }

            string priorityValue;
            switch (priority)
            {
                case MessagePriority.Important:
                    priorityValue = "important";
                    break;
                case MessagePriority.Urgent:
                    priorityValue = "urgent";
                    break;
                default:
                    throw new ArgumentOutOfRangeException(nameof(priority), priority, "Unknown message priority.");
            }

            Dictionary<string, object> priorityMetadata = new Dictionary<string, object>
            {
                ["priority"] = priorityValue,
                ["requested_ack"] = requestedAck
            };
            if (persistentNotifications)
            {
                priorityMetadata.Add("persistent_notifications", true);
            }

            return new Dictionary<string, object>
            {
                ["priority"] = priorityMetadata
            };
        }

        /// <summary>
        /// Update message text for specified post identifier.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <param name="newText"> New message text (Markdown supported). </param>
        /// <param name="rawProps"> A general JSON property bag to attach to the post. </param>
        /// <returns> Updated post. </returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when message length exceed maximum limit of characters, see <see cref="MattermostApiLimits.MaxPostMessageLength"/>.</exception>
        public Task<Post> UpdatePostWithRawPropsAsync(string postId, string newText, IDictionary<string, object>? rawProps = null)
        {
            CheckDisposed();
            ValidatePostMessageLength(newText, nameof(newText));
            var body = new
            {
                message = newText,
                props = rawProps
            };
            string url = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/patch";
            return SendRequestAsync<Post>(HttpMethod.Put, url, body);
        }

        /// <summary>
        /// Update message text for specified post identifier.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <param name="newText"> New message text (Markdown supported). </param>
        /// <param name="props"> Props object to attach to the post. </param>
        /// <returns> Updated post. </returns>
        /// <exception cref="ArgumentOutOfRangeException">Thrown when message length exceed maximum limit of characters, see <see cref="MattermostApiLimits.MaxPostMessageLength"/>.</exception>
        public Task<Post> UpdatePostAsync(string postId, string newText, PostProps? props = null)
        {
            CheckDisposed();
            ValidatePostMessageLength(newText, nameof(newText));
            var body = new
            {
                message = newText,
                props
            };
            string url = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/patch";
            return SendRequestAsync<Post>(HttpMethod.Put, url, body);
        }

        /// <inheritdoc />
        public Task<Post> PatchPostAsync(string postId, string? text = null, IDictionary<string, object>? props = null,
            IList<string>? fileIds = null, bool? isPinned = null, bool? hasReactions = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ValidatePostId(postId);
            cancellationToken.ThrowIfCancellationRequested();

            Dictionary<string, object> body = new Dictionary<string, object>();
            if (text is string message)
            {
                ValidatePostMessageLength(message, nameof(text));
                body["message"] = message;
            }
            if (props is IDictionary<string, object> properties)
            {
                body["props"] = properties;
            }
            if (fileIds is IList<string> files)
            {
                body["file_ids"] = files;
            }
            if (isPinned is bool pinned)
            {
                body["is_pinned"] = pinned;
            }
            if (hasReactions is bool reactions)
            {
                body["has_reactions"] = reactions;
            }

            string url = Routes.Posts + "/" + Uri.EscapeDataString(postId.Trim()) + "/patch";
            return SendRequestAsync<Post>(HttpMethod.Put, url, body, cancellationToken);
        }

        /// <summary>
        /// Delete post with specified post identifier.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <returns> True if deleted, otherwise false. </returns>
        public Task DeletePostAsync(string postId)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)));
        }

        /// <summary>
        /// Get a page of posts in a channel.
        /// </summary>
        /// <param name="channelId"> Channel identifier. </param>
        /// <param name="page"> The page to select. </param>
        /// <param name="perPage"> The number of posts per page. </param>
        /// <param name="beforePostId"> A post id to select the posts that came before this one. </param>
        /// <param name="afterPostId"> A post id to select the posts that came after this one. </param>
        /// <param name="includeDeleted"> Whether to include deleted posts or not. Must have system admin permissions. </param>
        /// <param name="since"> Time to select modified posts after. </param>
        /// <returns> ChannelPosts object with posts. </returns>
        public Task<ChannelPostsResponse> GetChannelPostsAsync(string channelId, int page = 0,
            int perPage = 60, string? beforePostId = null, string? afterPostId = null,
            bool includeDeleted = false, DateTime? since = null)
        {
            CheckDisposed();
            string query = QueryHelpers.BuildChannelPostsQuery(page, perPage, beforePostId, afterPostId, includeDeleted, since);
            string url = Routes.Channels + "/" + EscapeReadIdentifier(channelId, nameof(channelId)) + "/posts?" + query;
            return SendRequestAsync<ChannelPostsResponse>(HttpMethod.Get, url);
        }

        /// <inheritdoc />
        public Task<ChannelPostsResponse> GetThreadPostsAsync(string postId, string? fromPostId = null, long? fromCreateAt = null)
        {
            CheckDisposed();
            string url = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/thread";
            if (fromCreateAt <= 0)
            {
                throw new ArgumentOutOfRangeException(nameof(fromCreateAt));
            }
            if (fromCreateAt.HasValue)
            {
                url += "?fromCreateAt=" + fromCreateAt.Value.ToString(CultureInfo.InvariantCulture);
            }
            if (!string.IsNullOrWhiteSpace(fromPostId))
            {
                if (!fromCreateAt.HasValue)
                {
                    throw new ArgumentException("When using fromPostId, pass the cursor post's CreatedAt as fromCreateAt.", nameof(fromCreateAt));
                }
                url += "&fromPost=" + Uri.EscapeDataString(fromPostId!.Trim());
            }
            return SendRequestAsync<ChannelPostsResponse>(HttpMethod.Get, url);
        }

        /// <summary>
        /// Get post by identifier.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <returns> Post information. </returns>
        public Task<Post> GetPostAsync(string postId)
        {
            CheckDisposed();
            return SendRequestAsync<Post>(HttpMethod.Get, Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)));
        }

        /// <inheritdoc />
        public Task<IList<Post>> GetPostsByIdsAsync(IEnumerable<string> postIds, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (postIds is null)
            {
                throw new ArgumentNullException(nameof(postIds));
            }
            cancellationToken.ThrowIfCancellationRequested();

            List<string> ids = new List<string>();
            foreach (string postId in postIds)
            {
                if (string.IsNullOrWhiteSpace(postId))
                {
                    throw new ArgumentException("Post IDs cannot contain null, empty, or whitespace values.", nameof(postIds));
                }
                ids.Add(postId.Trim());
                if (ids.Count > MattermostApiLimits.MaxPostIdsPerRequest)
                {
                    throw new ArgumentException($"At most {MattermostApiLimits.MaxPostIdsPerRequest} post IDs can be requested at once.", nameof(postIds));
                }
            }
            if (ids.Count == 0)
            {
                throw new ArgumentException("At least one post ID is required.", nameof(postIds));
            }

            return SendRequestAsync<IList<Post>>(HttpMethod.Post, Routes.Posts + "/ids", ids, cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelPostsResponse> GetPinnedPostsAsync(string channelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(channelId))
            {
                throw new ArgumentException("Channel ID cannot be null or empty.", nameof(channelId));
            }
            cancellationToken.ThrowIfCancellationRequested();

            string url = Routes.Channels + "/" + Uri.EscapeDataString(channelId.Trim()) + "/pinned";
            return SendRequestAsync<ChannelPostsResponse>(HttpMethod.Get, url, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<FileDetails>> GetPostFilesAsync(string postId, bool includeDeleted = false, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ValidatePostId(postId);
            cancellationToken.ThrowIfCancellationRequested();

            string url = Routes.Posts + "/" + Uri.EscapeDataString(postId.Trim()) + "/files/info";
            if (includeDeleted)
            {
                url += "?include_deleted=true";
            }
            return SendRequestAsync<IList<FileDetails>>(
                HttpMethod.Get,
                url,
                cancellationToken: cancellationToken,
                nullResultFactory: () => new List<FileDetails>());
        }

        /// <summary>
        /// Add current user's reaction to a post.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <param name="emojiName"> Emoji name without surrounding colons. </param>
        /// <returns> Created reaction information. </returns>
        public async Task<Reaction> AddReactionAsync(string postId, string emojiName)
        {
            CheckDisposed();
            ValidatePostId(postId);
            string sanitizedEmojiName = SanitizeEmojiName(emojiName, nameof(emojiName));
            await CheckAuthorizedAsync().ConfigureAwait(false);
            var body = new
            {
                user_id = CurrentUserInfo.Id,
                post_id = postId,
                emoji_name = sanitizedEmojiName
            };

            return await SendRequestAsync<Reaction>(HttpMethod.Post, Routes.Reactions, body).ConfigureAwait(false);
        }

        /// <summary>
        /// Remove a reaction from a post.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <param name="emojiName"> Emoji name without surrounding colons. </param>
        /// <param name="userId"> User identifier. Defaults to current user. </param>
        public async Task RemoveReactionAsync(string postId, string emojiName, string? userId = null)
        {
            CheckDisposed();
            ValidatePostId(postId);
            string sanitizedEmojiName = SanitizeEmojiName(emojiName, nameof(emojiName));
            await CheckAuthorizedAsync().ConfigureAwait(false);

            string reactionUserId = userId ?? string.Empty;
            if (string.IsNullOrWhiteSpace(reactionUserId))
            {
                reactionUserId = CurrentUserInfo.Id;
            }

            string url = Routes.Users
                + "/" + Uri.EscapeDataString(reactionUserId)
                + "/posts/" + Uri.EscapeDataString(postId)
                + "/reactions/" + Uri.EscapeDataString(sanitizedEmojiName);

            await SendRequestAsync(HttpMethod.Delete, url).ConfigureAwait(false);
        }

        /// <summary>
        /// Get reactions for a post.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        /// <returns> Reactions for the post. </returns>
        public Task<IList<Reaction>> GetReactionsAsync(string postId)
        {
            CheckDisposed();
            ValidatePostId(postId);
            string url = Routes.Posts + "/" + Uri.EscapeDataString(postId) + "/reactions";
            return SendRequestAsync<IList<Reaction>>(
                HttpMethod.Get,
                url,
                nullResultFactory: () => new List<Reaction>());
        }

        /// <summary>
        /// Pin a post to its channel.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        public Task PinPostAsync(string postId)
        {
            CheckDisposed();
            ValidatePostId(postId);
            return SendRequestAsync(HttpMethod.Post, Routes.Posts + "/" + Uri.EscapeDataString(postId) + "/pin");
        }

        /// <summary>
        /// Unpin a post from its channel.
        /// </summary>
        /// <param name="postId"> Post identifier. </param>
        public Task UnpinPostAsync(string postId)
        {
            CheckDisposed();
            ValidatePostId(postId);
            return SendRequestAsync(HttpMethod.Post, Routes.Posts + "/" + Uri.EscapeDataString(postId) + "/unpin");
        }

        private static void ValidatePostMessageLength(string message, string parameterName)
        {
            int length = message.Length;
            if (length <= MattermostApiLimits.MaxPostMessageLength)
            {
                return;
            }

            for (int index = 0; index < message.Length - 1; index++)
            {
                if (char.IsSurrogatePair(message, index))
                {
                    length--;
                    index++;
                }
            }

            if (length > MattermostApiLimits.MaxPostMessageLength)
            {
                throw new ArgumentOutOfRangeException(parameterName,
                    $"The message length exceeds the maximum number of characters allowed ({length} > {MattermostApiLimits.MaxPostMessageLength})");
            }
        }

        private static void ValidatePostId(string postId)
        {
            if (string.IsNullOrWhiteSpace(postId))
            {
                throw new ArgumentException("Post ID cannot be null or empty.", nameof(postId));
            }
        }

        private static string SanitizeEmojiName(string emojiName, string parameterName)
        {
            if (string.IsNullOrWhiteSpace(emojiName))
            {
                throw new ArgumentException("Emoji name cannot be null or empty.", parameterName);
            }

            string sanitizedEmojiName = emojiName.Trim().Trim(':');
            if (string.IsNullOrWhiteSpace(sanitizedEmojiName))
            {
                throw new ArgumentException("Emoji name cannot be null or empty.", parameterName);
            }

            return sanitizedEmojiName;
        }
    }
}
