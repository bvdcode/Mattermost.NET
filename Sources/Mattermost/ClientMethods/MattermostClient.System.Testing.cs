using Mattermost.Constants;
using System;
using System.Net;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<byte[]> GetImageByUrlAsync(string imageUrl, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(imageUrl, nameof(imageUrl));
            string value = imageUrl.Trim();
            bool isRootRelative = value.StartsWith("/", StringComparison.Ordinal)
                && !value.StartsWith("//", StringComparison.Ordinal)
                && !value.StartsWith("/\\", StringComparison.Ordinal);
            if (!isRootRelative && (!Uri.TryCreate(value, UriKind.Absolute, out Uri? target)
                || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps)
                || string.IsNullOrEmpty(target.Host)))
            {
                throw new ArgumentException("The image URL must be absolute HTTP(S) or start with a single slash.", nameof(imageUrl));
            }
            cancellationToken.ThrowIfCancellationRequested();
            string route = Routes.ImageProxy + "?url=" + Uri.EscapeDataString(value);
            return GetBinaryContentAsync(route, cancellationToken, diagnosticRoute: Routes.ImageProxy);
        }

        /// <inheritdoc />
        public async Task<Uri?> RunManualTestAsync(string test, string? uniqueId = null, string? username = null, string? teamName = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            ThrowIfWhiteSpace(test, nameof(test));
            string route = Routes.ManualTest + "?test=" + Uri.EscapeDataString(test.Trim());
            route = AppendManualTestParameter(route, "uid", uniqueId);
            route = AppendManualTestParameter(route, "username", username);
            route = AppendManualTestParameter(route, "teamname", teamName);
            using HttpRequestMessage request = new HttpRequestMessage(HttpMethod.Get, BuildRequestUri(route));
            using HttpResponseMessage response = await SendRestrictedHttpRequestAsync(request, cancellationToken).ConfigureAwait(false);
            if (response.StatusCode == HttpStatusCode.TemporaryRedirect)
            {
                return response.Headers.Location;
            }
            if (!response.IsSuccessStatusCode)
            {
                string json = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, json, HttpMethod.Get, Routes.ManualTest);
            }
            return null;
        }

        private static string AppendManualTestParameter(string route, string key, string? value)
        {
            if (string.IsNullOrWhiteSpace(value))
            {
                return route;
            }
            return route + "&" + key + "=" + Uri.EscapeDataString(value!.Trim());
        }
    }
}
