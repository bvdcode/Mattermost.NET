using Mattermost.Models.PropertySystem;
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
        private const int MaxPropertyValuePatchItems = 50;

        /// <inheritdoc />
        public Task<IList<PropertyValue>> GetPropertyValuesAsync(string groupName, string objectType, string targetId,
            PropertyPageOptions? page = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetPropertyValuesCoreAsync(PropertyValuesRoute(groupName, objectType, targetId), page, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<PropertyValue>> GetSystemPropertyValuesAsync(string groupName, PropertyPageOptions? page = null,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return GetPropertyValuesCoreAsync(PropertyGroupRoute(groupName) + "/system/values", page, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<PropertyValue>> PatchPropertyValuesAsync(string groupName, string objectType, string targetId,
            IReadOnlyDictionary<string, JsonElement> values, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return PatchPropertyValuesCoreAsync(PropertyValuesRoute(groupName, objectType, targetId), values, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<PropertyValue>> PatchSystemPropertyValuesAsync(string groupName, IReadOnlyDictionary<string, JsonElement> values,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return PatchPropertyValuesCoreAsync(PropertyGroupRoute(groupName) + "/system/values", values, cancellationToken);
        }

        private Task<IList<PropertyValue>> GetPropertyValuesCoreAsync(string route, PropertyPageOptions? page, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<PropertyValue>>(HttpMethod.Get, AppendPropertyQuery(route, BuildPropertyPageQuery(page)),
                cancellationToken: cancellationToken, nullResultFactory: () => new List<PropertyValue>());
        }

        private Task<IList<PropertyValue>> PatchPropertyValuesCoreAsync(string route, IReadOnlyDictionary<string, JsonElement> values,
            CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidatePropertyValuePatch(values, cancellationToken);
            List<object> body = new List<object>(values.Count);
            foreach (KeyValuePair<string, JsonElement> item in values)
            {
                body.Add(new { field_id = item.Key, value = item.Value });
            }
            return SendRequestAsync<IList<PropertyValue>>(new HttpMethod("PATCH"), route, JsonSerializer.SerializeToElement(body), cancellationToken,
                nullResultFactory: () => new List<PropertyValue>());
        }

        private static void ValidatePropertyValuePatch(IReadOnlyDictionary<string, JsonElement> values, CancellationToken cancellationToken)
        {
            if (values is null) { throw new ArgumentNullException(nameof(values)); }
            if (values.Count == 0 || values.Count > MaxPropertyValuePatchItems)
            {
                throw new ArgumentException($"Specify between 1 and {MaxPropertyValuePatchItems} field values.", nameof(values));
            }
            foreach (KeyValuePair<string, JsonElement> item in values)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(item.Key) || item.Value.ValueKind == JsonValueKind.Undefined)
                {
                    throw new ArgumentException("Each entry requires a field identifier and a defined JSON value.", nameof(values));
                }
            }
        }

        private static string PropertyValuesRoute(string groupName, string objectType, string targetId)
        {
            return PropertyGroupRoute(groupName) + "/" + EscapeReadIdentifier(objectType, nameof(objectType)) +
                "/values/" + EscapeReadIdentifier(targetId, nameof(targetId));
        }
    }
}
