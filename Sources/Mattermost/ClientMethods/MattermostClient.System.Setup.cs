using Mattermost.Constants;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task RestartServerAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Post, Routes.ServerRestart, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task CompleteFirstAdminOnboardingAsync(string? organization = null, IReadOnlyCollection<string>? pluginIds = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            Dictionary<string, object> body = new Dictionary<string, object>();
            AddIfNotEmpty(body, "organization", organization);
            if (pluginIds is object && pluginIds.Count > 0)
            {
                body.Add("install_plugins", PrepareStringBatch(pluginIds, nameof(pluginIds)));
            }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.System + "/onboarding/complete", body, cancellationToken);
        }

        /// <inheritdoc />
        public Task UploadAuditLogCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(Routes.AuditLogCertificate, certificate, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteAuditLogCertificateAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return SendRequestAsync(HttpMethod.Delete, Routes.AuditLogCertificate, cancellationToken: cancellationToken);
        }
    }
}
