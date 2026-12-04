using Mattermost.Constants;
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
        public Task TestSiteUrlAsync(string siteUrl, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(siteUrl) || !Uri.TryCreate(siteUrl.Trim(), UriKind.Absolute, out Uri target)
                || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("Site URL must be an absolute HTTP or HTTPS URL.", nameof(siteUrl));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.SiteUrlTest, new { site_url = siteUrl.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task TestFileStoreConnectionAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.FileStoreTest, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task TestS3ConnectionAsync(IDictionary<string, JsonElement>? configuration = null,
            CancellationToken cancellationToken = default)
        {
            return TestServerConnectionAsync(Routes.S3ConnectionTest, configuration, cancellationToken);
        }

        /// <inheritdoc />
        public Task SendTestEmailAsync(IDictionary<string, JsonElement>? configuration = null, CancellationToken cancellationToken = default)
        {
            return TestServerConnectionAsync(Routes.EmailTest, configuration, cancellationToken);
        }

        private Task TestServerConnectionAsync(string route, IDictionary<string, JsonElement>? configuration, CancellationToken cancellationToken)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, JsonElement>? body = configuration is null ? null : PrepareServerConfiguration(configuration, cancellationToken);
            return SendRequestAsync(HttpMethod.Post, route, body, cancellationToken);
        }
    }
}
