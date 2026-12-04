using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.Posts;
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
        public Task<PostAcknowledgement> AcknowledgePostAsync(string userId, string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync<PostAcknowledgement>(HttpMethod.Post, PostAcknowledgementRoute(userId, postId),
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task RemovePostAcknowledgementAsync(string userId, string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, PostAcknowledgementRoute(userId, postId), cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<RevealedPost> RevealBurnOnReadPostAsync(string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/reveal";
            return SendRequestAsync<RevealedPost>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task BurnPostAsync(string postId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/burn";
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task MovePostThreadAsync(string postId, string destinationChannelId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/move";
            if (string.IsNullOrWhiteSpace(destinationChannelId))
            {
                throw new ArgumentException("A destination channel identifier is required.", nameof(destinationChannelId));
            }
            return SendRequestAsync(HttpMethod.Post, route, new { channel_id = destinationChannelId.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public async Task<string> RewritePostAsync(string agentId, string message, PostRewriteAction action, string? customPrompt = null,
            string? rootId = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(agentId))
            {
                throw new ArgumentException("An agent identifier is required.", nameof(agentId));
            }
            if (message is null)
            {
                throw new ArgumentNullException(nameof(message));
            }
            string rewriteAction = action switch
            {
                PostRewriteAction.Custom => "custom",
                PostRewriteAction.Shorten => "shorten",
                PostRewriteAction.Elaborate => "elaborate",
                PostRewriteAction.ImproveWriting => "improve_writing",
                PostRewriteAction.FixSpelling => "fix_spelling",
                PostRewriteAction.Simplify => "simplify",
                PostRewriteAction.Summarize => "summarize",
                _ => throw new ArgumentOutOfRangeException(nameof(action))
            };
            Dictionary<string, string> payload = new Dictionary<string, string>
            {
                ["agent_id"] = agentId.Trim(),
                ["message"] = message,
                ["action"] = rewriteAction
            };
            if (customPrompt is object)
            {
                payload.Add("custom_prompt", customPrompt);
            }
            if (!string.IsNullOrWhiteSpace(rootId))
            {
                payload.Add("root_id", rootId!.Trim());
            }
            JsonElement response = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.Posts + "/rewrite",
                payload, cancellationToken).ConfigureAwait(false);
            return response.GetProperty("rewritten_text").GetString() ?? throw new JsonException("The rewrite did not return text.");
        }

        /// <inheritdoc />
        public Task<PostActionResponse> PerformPostActionAsync(string postId, string actionId, PostActionRequest? request = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.Posts + "/" + EscapeReadIdentifier(postId, nameof(postId)) + "/actions/"
                + EscapeReadIdentifier(actionId, nameof(actionId));
            JsonElement? payload = request is null ? (JsonElement?)null : JsonSerializer.SerializeToElement(request);
            return SendRequestAsync<PostActionResponse>(HttpMethod.Post, route, payload, cancellationToken);
        }

        private static string PostAcknowledgementRoute(string userId, string postId)
        {
            return Routes.Users + "/" + EscapeReadIdentifier(userId, nameof(userId)) + "/posts/"
                + EscapeReadIdentifier(postId, nameof(postId)) + "/ack";
        }
    }
}
