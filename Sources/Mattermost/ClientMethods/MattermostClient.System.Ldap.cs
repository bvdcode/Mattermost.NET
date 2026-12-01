using Mattermost.Constants;
using Mattermost.Enums;
using Mattermost.Models.Ldap;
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
        private const string LdapCertificates = Routes.Ldap + "/certificate";

        /// <inheritdoc />
        public Task SyncLdapAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.Ldap + "/sync", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task TestLdapConfigurationAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.Ldap + "/test", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task TestLdapConnectionAsync(JsonElement settings, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.Ldap + "/test_connection", SnapshotLdapSettings(settings), cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<LdapDiagnosticResult>> TestLdapDiagnosticsAsync(LdapDiagnosticTest test, JsonElement settings,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string filter = test switch
            {
                LdapDiagnosticTest.Filters => "filters",
                LdapDiagnosticTest.Attributes => "attributes",
                LdapDiagnosticTest.GroupAttributes => "group_attributes",
                _ => throw new ArgumentOutOfRangeException(nameof(test))
            };
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<LdapDiagnosticResult>>(HttpMethod.Post, Routes.Ldap + "/test_diagnostics?test=" + filter,
                SnapshotLdapSettings(settings), cancellationToken, nullResultFactory: () => new List<LdapDiagnosticResult>());
        }

        /// <inheritdoc />
        public Task MigrateLdapIdAsync(string toAttribute, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(toAttribute)) { throw new ArgumentException("An LDAP attribute is required.", nameof(toAttribute)); }
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Post, Routes.Ldap + "/migrateid", new { toAttribute = toAttribute.Trim() }, cancellationToken);
        }

        /// <inheritdoc />
        public Task SetLdapPublicCertificateAsync(byte[] certificate, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(LdapCertificates + "/public", certificate, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task SetLdapPrivateKeyAsync(byte[] privateKey, string fileName, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return UploadAuthenticationCertificateAsync(LdapCertificates + "/private", privateKey, fileName, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteLdapPublicCertificateAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, LdapCertificates + "/public", cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteLdapPrivateKeyAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, LdapCertificates + "/private", cancellationToken: cancellationToken);
        }

        private static JsonElement SnapshotLdapSettings(JsonElement settings)
        {
            if (settings.ValueKind != JsonValueKind.Object || settings.TryGetProperty("LdapSettings", out _))
            {
                throw new ArgumentException("Provide the LDAP settings object, without a surrounding configuration section.", nameof(settings));
            }
            return settings.Clone();
        }
    }
}
