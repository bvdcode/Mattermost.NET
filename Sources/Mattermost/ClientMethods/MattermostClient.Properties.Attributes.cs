using Mattermost.Constants;
using Mattermost.Models.PropertySystem;
using System.Collections.Generic;
using System.Net.Http;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string AccessControlProperties = Routes.PropertyGroups + "/access_control";
        private const string ChannelAttributeFields = AccessControlProperties + "/channel/fields";

        /// <inheritdoc />
        public Task<GlobalAttributeListing> SearchGlobalAttributesAsync(string? term = null, string? source = null, string? resourceType = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> filters = new Dictionary<string, object>();
            AddPropertyFilter(filters, "term", term);
            AddPropertyFilter(filters, "source", source);
            AddPropertyFilter(filters, "resource_type", resourceType);
            return SendRequestAsync<GlobalAttributeListing>(HttpMethod.Post, AccessControlProperties + "/attributes/search", filters, cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelAttributeComplianceSummary> GetNewChannelAttributeComplianceSummaryAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelAttributeComplianceSummary>(HttpMethod.Get, ChannelAttributeFields + "/missing_values/summary",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelAttributeComplianceSummary> GetChannelAttributeComplianceSummaryAsync(string fieldId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelAttributeComplianceSummary>(HttpMethod.Get, MissingAttributeRoute(fieldId) + "/summary",
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelsMissingAttributeValuePage> GetChannelsMissingAttributeValueAsync(string fieldId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = MissingAttributeRoute(fieldId) + "?" + BuildChannelPageQuery(page, perPage);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelsMissingAttributeValuePage>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<ChannelAttributeNotifyResult> NotifyChannelAdminsOfMissingAttributeAsync(string fieldId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<ChannelAttributeNotifyResult>(HttpMethod.Post, MissingAttributeRoute(fieldId) + "/notify",
                cancellationToken: cancellationToken);
        }

        private static string MissingAttributeRoute(string fieldId)
        {
            return ChannelAttributeFields + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId)) + "/missing_values";
        }
    }
}
