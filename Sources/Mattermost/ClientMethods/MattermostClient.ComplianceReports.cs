using Mattermost.Constants;
using Mattermost.Helpers;
using Mattermost.Models.Compliance;
using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        /// <inheritdoc />
        public Task<ComplianceReport> CreateComplianceReportAsync(string description, long startAt, long endAt,
            string? keywords = null, string? emails = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            if (string.IsNullOrWhiteSpace(description)) { throw new ArgumentException("Report description is required.", nameof(description)); }
            if (startAt == 0) { throw new ArgumentOutOfRangeException(nameof(startAt)); }
            if (endAt == 0 || endAt <= startAt) { throw new ArgumentOutOfRangeException(nameof(endAt)); }
            cancellationToken.ThrowIfCancellationRequested();
            var body = new
            {
                desc = description,
                start_at = startAt,
                end_at = endAt,
                keywords = keywords ?? string.Empty,
                emails = emails ?? string.Empty
            };
            return SendRequestAsync<ComplianceReport>(HttpMethod.Post, Routes.ComplianceReports, body, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<ComplianceReport>> GetComplianceReportsAsync(int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ComplianceReports + "?" + QueryHelpers.BuildPagedQuery(page, perPage);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<ComplianceReport>>(HttpMethod.Get, route, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<ComplianceReport>());
        }

        /// <inheritdoc />
        public Task<ComplianceReport> GetComplianceReportAsync(string reportId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ComplianceReports + "/" + EscapeReadIdentifier(reportId, nameof(reportId));
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ComplianceReport>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<byte[]> DownloadComplianceReportAsync(string reportId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = Routes.ComplianceReports + "/" + EscapeReadIdentifier(reportId, nameof(reportId)) + "/download";
            cancellationToken.ThrowIfCancellationRequested();
            return GetBinaryContentAsync(route, cancellationToken);
        }
    }
}
