using System;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private async Task UploadAuthenticationCertificateAsync(string route, byte[] data, string fileName, CancellationToken cancellationToken)
        {
            if (data is null) { throw new ArgumentNullException(nameof(data)); }
            if (data.Length == 0) { throw new ArgumentException("The certificate or key cannot be empty.", nameof(data)); }
            if (string.IsNullOrWhiteSpace(fileName)) { throw new ArgumentException("A filename is required.", nameof(fileName)); }
            cancellationToken.ThrowIfCancellationRequested();
            using MultipartFormDataContent content = new MultipartFormDataContent();
            using ByteArrayContent certificate = new ByteArrayContent((byte[])data.Clone());
            content.Add(certificate, "certificate", fileName.Trim());
            using HttpResponseMessage response = await SendHttpRequestAsync(HttpMethod.Post, route,
                content: content, cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!response.IsSuccessStatusCode)
            {
                string error = await response.Content.ReadAsStringAsync().ConfigureAwait(false);
                throw CreateRequestException(response, error, HttpMethod.Post, route);
            }
        }
    }
}
