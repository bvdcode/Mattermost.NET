using Mattermost.Constants;
using Mattermost.Models;
using System;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public async Task<JsonElement?> AcknowledgePushNotificationAsync(PushNotificationAcknowledgement acknowledgement,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (acknowledgement is null)
            {
                throw new ArgumentNullException(nameof(acknowledgement));
            }
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, Routes.PushNotificationAck,
                JsonSerializer.SerializeToElement(acknowledgement), cancellationToken: cancellationToken).ConfigureAwait(false);
            string body = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                throw CreateRequestException(response, body, HttpMethod.Post, Routes.PushNotificationAck);
            }
            if (string.IsNullOrWhiteSpace(body))
            {
                return null;
            }
            return JsonSerializer.Deserialize<JsonElement?>(body);
        }
    }
}
