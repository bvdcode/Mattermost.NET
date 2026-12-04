using Mattermost.Constants;
using Mattermost.Models;
using Mattermost.Models.Federation;
using System;
using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Headers;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<RemoteClusterPing> PingRemoteClusterAsync(RemoteClusterCredentials credentials, CancellationToken cancellationToken = default)
        {
            long sentAt = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            RemoteClusterMessage message = CreatePeerMessage("ping", JsonSerializer.SerializeToElement(new { sent_at = sentAt }), sentAt);
            return ReadPeerFrameResponseAsync<RemoteClusterPing>(credentials, Routes.RemoteClusters + "/ping", message, cancellationToken);
        }

        /// <inheritdoc />
        public Task<RemoteClusterMessageResponse> SendRemoteClusterMessageAsync(RemoteClusterCredentials credentials,
            RemoteClusterMessage message, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (message is null)
            {
                throw new ArgumentNullException(nameof(message));
            }
            ThrowIfWhiteSpace(message.Id, nameof(message.Id));
            ThrowIfWhiteSpace(message.Topic, nameof(message.Topic));
            if (message.Payload.ValueKind == JsonValueKind.Undefined)
            {
                throw new ArgumentException("A JSON message payload is required.", nameof(message));
            }
            return ReadPeerFrameResponseAsync<RemoteClusterMessageResponse>(credentials, Routes.RemoteClusters + "/msg", message,
                cancellationToken);
        }

        /// <inheritdoc />
        public async Task ConfirmRemoteClusterInviteAsync(RemoteClusterCredentials credentials, JsonElement confirmation,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (confirmation.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("The native confirmation payload must be a JSON object.", nameof(confirmation));
            }
            RemoteClusterMessage message = CreatePeerMessage("invitation", confirmation, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
            using HttpResponseMessage response = await SendPeerFrameAsync(credentials, Routes.RemoteClusters + "/confirm_invite", message,
                cancellationToken).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task<FileDetails?> UploadRemoteClusterDataAsync(RemoteClusterCredentials credentials, string uploadId, Stream data,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ValidatePeerCredentials(credentials);
            string route = Routes.RemoteClusters + "/upload/" + EscapeReadIdentifier(uploadId, nameof(uploadId));
            using StreamContent content = CreatePeerStreamContent(data, nameof(data));
            content.Headers.ContentType = new MediaTypeHeaderValue("application/octet-stream");
            using HttpResponseMessage response = await SendPeerRequestAsync(credentials, route, content, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.NoContent)
            {
                return null;
            }
            return await ReadPeerBodyAsync<FileDetails>(response).ConfigureAwait(false);
        }

        /// <inheritdoc />
        public async Task SetRemoteClusterProfileImageAsync(RemoteClusterCredentials credentials, string userId, string fileName, Stream image,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ValidatePeerCredentials(credentials);
            string route = Routes.RemoteClusters + "/" + EscapeReadIdentifier(userId, nameof(userId)) + "/image";
            ThrowIfWhiteSpace(fileName, nameof(fileName));
            using MultipartFormDataContent form = new MultipartFormDataContent();
            using StreamContent content = CreatePeerStreamContent(image, nameof(image));
            form.Add(content, "image", fileName.Trim());
            using HttpResponseMessage response = await SendPeerRequestAsync(credentials, route, form, cancellationToken).ConfigureAwait(false);
        }

        private static RemoteClusterMessage CreatePeerMessage(string topic, JsonElement payload, long sentAt)
        {
            return new RemoteClusterMessage
            {
                Id = Guid.NewGuid().ToString("N").Substring(0, 26),
                Topic = topic,
                CreatedAt = sentAt,
                Payload = payload
            };
        }

        private async Task<TResult> ReadPeerFrameResponseAsync<TResult>(RemoteClusterCredentials credentials, string route,
            RemoteClusterMessage message, CancellationToken cancellationToken) where TResult : class
        {
            using HttpResponseMessage response = await SendPeerFrameAsync(credentials, route, message, cancellationToken).ConfigureAwait(false);
            return await ReadPeerBodyAsync<TResult>(response).ConfigureAwait(false);
        }

        private async Task<HttpResponseMessage> SendPeerFrameAsync(RemoteClusterCredentials credentials, string route, RemoteClusterMessage message,
            CancellationToken cancellationToken)
        {
            CheckDisposed();
            ValidatePeerCredentials(credentials);
            string json = JsonSerializer.Serialize(new { remote_id = credentials.RemoteId, msg = message });
            using StringContent content = new StringContent(json, Encoding.UTF8, "application/json");
            return await SendPeerRequestAsync(credentials, route, content, cancellationToken).ConfigureAwait(false);
        }

        private async Task<HttpResponseMessage> SendPeerRequestAsync(RemoteClusterCredentials credentials, string route,
            HttpContent content, CancellationToken cancellationToken)
        {
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, BuildRequestUri(route)) { Content = content };
            request.Headers.Add("X-RemoteCluster-Id", credentials.RemoteId);
            request.Headers.Add("X-RemoteCluster-Token", credentials.Token);
            HttpResponseMessage response;
            try
            {
                response = await SendRestrictedHttpRequestAsync(request, cancellationToken, useExtendedTimeout: true).ConfigureAwait(false);
            }
            finally
            {
                request.Content = null;
            }
            if (!response.IsSuccessStatusCode)
            {
                using (response)
                {
                    string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                    throw CreateRequestException(response, json, HttpMethod.Post, route);
                }
            }
            return response;
        }

        private static async Task<TResult> ReadPeerBodyAsync<TResult>(HttpResponseMessage response) where TResult : class
        {
            string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            return JsonSerializer.Deserialize<TResult>(json) ?? throw new JsonException("Mattermost returned no remote cluster response.");
        }

        private static StreamContent CreatePeerStreamContent(Stream data, string parameterName)
        {
            if (data is null)
            {
                throw new ArgumentNullException(parameterName);
            }
            if (!data.CanRead)
            {
                throw new ArgumentException("The supplied stream must be readable.", parameterName);
            }
            return new StreamContent(data);
        }

        private static void ValidatePeerCredentials(RemoteClusterCredentials credentials)
        {
            if (credentials is null)
            {
                throw new ArgumentNullException(nameof(credentials));
            }
        }
    }
}
