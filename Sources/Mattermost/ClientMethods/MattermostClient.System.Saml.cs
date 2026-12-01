using Mattermost.Constants;
using Mattermost.Models.Saml;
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
        private const string SamlCertificates = Routes.Saml + "/certificate";

        /// <inheritdoc />
        public Task<byte[]> GetSamlMetadataAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return GetBinaryContentAsync(Routes.Saml + "/metadata", cancellationToken, requiresAuthorization: false);
        }

        /// <inheritdoc />
        public Task<SamlIdentityProviderMetadata> GetSamlIdentityProviderMetadataAsync(string metadataUrl,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(metadataUrl) || !Uri.TryCreate(metadataUrl.Trim(), UriKind.Absolute, out Uri target)
                || (target.Scheme != Uri.UriSchemeHttp && target.Scheme != Uri.UriSchemeHttps))
            {
                throw new ArgumentException("An absolute HTTP or HTTPS metadata URL is required.", nameof(metadataUrl));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<SamlIdentityProviderMetadata>(HttpMethod.Post, Routes.Saml + "/metadatafromidp",
                new { saml_metadata_url = target.AbsoluteUri }, cancellationToken);
        }

        /// <inheritdoc />
        public Task<SamlCertificateStatus> GetSamlCertificateStatusAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<SamlCertificateStatus>(HttpMethod.Get, SamlCertificates + "/status", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task SetSamlPublicCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(SamlCertificates + "/public", certificate, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task SetSamlPrivateKeyAsync(byte[] privateKey, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(SamlCertificates + "/private", privateKey, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task SetSamlIdentityProviderCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(SamlCertificates + "/idp", certificate, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteSamlPublicCertificateAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, SamlCertificates + "/public", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteSamlPrivateKeyAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, SamlCertificates + "/private", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteSamlIdentityProviderCertificateAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, SamlCertificates + "/idp", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<int> ResetSamlAuthDataToEmailAsync(bool dryRun, IReadOnlyCollection<string>? userIds = null, bool includeDeleted = false,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            List<string>? ids = null;
            if (userIds is object)
            {
                ids = new List<string>(userIds.Count);
                foreach (string id in userIds)
                {
                    if (string.IsNullOrWhiteSpace(id)) { throw new ArgumentException("A user identifier cannot be blank.", nameof(userIds)); }
                    ids.Add(id.Trim());
                }
                if (ids.Count == 0)
                {
                    throw new ArgumentException("Provide at least one user identifier, or null to select all eligible users.", nameof(userIds));
                }
            }
            JsonElement result = await SendRequestAsync<JsonElement>(HttpMethod.Post, Routes.Saml + "/reset_auth_data",
                new { include_deleted = includeDeleted, dry_run = dryRun, user_ids = ids }, cancellationToken).ConfigureAwait(false);
            return result.GetProperty("num_affected").GetInt32();
        }
    }
}
