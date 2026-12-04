using Mattermost.Constants;
using System;
using System.Net.Http;
using System.Text;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public async Task PostCwsWebhookAsync(string cloudToken, JsonElement payload, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(cloudToken, nameof(cloudToken));
            if (payload.ValueKind != JsonValueKind.Object)
            {
                throw new ArgumentException("A CWS webhook requires a JSON object.", nameof(payload));
            }
            cancellationToken.ThrowIfCancellationRequested();
            string route = Routes.Cloud + "/webhook";
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Post, BuildRequestUri(route));
            request.Headers.Add("X-Cloud-Token", cloudToken);
            request.Content = new StringContent(payload.GetRawText(), Encoding.UTF8, "application/json");
            using HttpResponseMessage response = await SendRestrictedHttpRequestAsync(request, cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string error = (await response.Content.ReadAsStringAsync().ConfigureAwait(false)).Replace(cloudToken, "[hidden]");
                throw CreateRequestException(response, error, HttpMethod.Post, route);
            }
        }
    }
}
