using Mattermost.Constants;
using Mattermost.Models;
using System;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<byte[]> GetPublicFileAsync(string fileId, string publicLinkHash, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            (string route, string diagnosticRoute) = BuildPublicFileRoute(fileId, publicLinkHash);
            cancellationToken.ThrowIfCancellationRequested();
            return GetBinaryContentAsync(route, cancellationToken, requiresAuthorization: false, diagnosticRoute: diagnosticRoute);
        }

        /// <inheritdoc />
        public Task<FileHeaders> GetPublicFileHeadersAsync(string fileId, string publicLinkHash, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            (string route, string diagnosticRoute) = BuildPublicFileRoute(fileId, publicLinkHash);
            cancellationToken.ThrowIfCancellationRequested();
            return GetFileHeadersCoreAsync(route, cancellationToken, requiresAuthorization: false, diagnosticRoute: diagnosticRoute);
        }

        private static (string Route, string DiagnosticRoute) BuildPublicFileRoute(string fileId, string publicLinkHash)
        {
            string id = EscapeReadIdentifier(fileId, nameof(fileId));
            if (string.IsNullOrWhiteSpace(publicLinkHash))
            {
                throw new ArgumentException("A public file link hash is required.", nameof(publicLinkHash));
            }
            string path = Routes.PublicFiles + "/" + id + "/public";
            return (path + "?h=" + Uri.EscapeDataString(publicLinkHash), path);
        }
    }
}
