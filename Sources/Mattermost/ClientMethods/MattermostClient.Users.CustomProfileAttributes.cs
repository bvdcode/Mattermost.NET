using Mattermost.Constants;
using Mattermost.Models.PropertySystem;
using System.Collections.Generic;
using System.Net.Http;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private const string CustomProfileFieldsRoute = Routes.CustomProfileAttributes + "/fields";

        /// <inheritdoc />
        public Task<IList<PropertyField>> GetCustomProfileAttributeFieldsAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<PropertyField>>(HttpMethod.Get, CustomProfileFieldsRoute, cancellationToken: cancellationToken,
                nullResultFactory: () => new List<PropertyField>());
        }

        /// <inheritdoc />
        public Task<PropertyField> CreateCustomProfileAttributeFieldAsync(PropertyField field, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> body = BuildPropertyFieldPayload(field);
            return SendRequestAsync<PropertyField>(HttpMethod.Post, CustomProfileFieldsRoute, JsonSerializer.SerializeToElement(body), cancellationToken);
        }

        /// <inheritdoc />
        public Task<PropertyField> PatchCustomProfileAttributeFieldAsync(string fieldId, PropertyFieldPatch patch,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = CustomProfileFieldsRoute + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId));
            cancellationToken.ThrowIfCancellationRequested();
            return PatchPropertyFieldCoreAsync(route, patch, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeleteCustomProfileAttributeFieldAsync(string fieldId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = CustomProfileFieldsRoute + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId));
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public async Task<string> GetCustomProfileAttributeGroupIdAsync(CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, string> result = await SendRequestAsync<Dictionary<string, string>>(HttpMethod.Get,
                Routes.CustomProfileAttributes + "/group", cancellationToken: cancellationToken).ConfigureAwait(false);
            if (!result.TryGetValue("id", out string? id) || string.IsNullOrWhiteSpace(id))
            {
                throw new JsonException("The custom profile attribute property group identifier is missing.");
            }
            return id!;
        }

        /// <inheritdoc />
        public Task<IDictionary<string, JsonElement>> GetUserCustomProfileAttributesAsync(string userId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = UserCustomProfileAttributesRoute(userId);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IDictionary<string, JsonElement>>(HttpMethod.Get, route, cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IDictionary<string, JsonElement>> PatchMyCustomProfileAttributesAsync(IReadOnlyDictionary<string, JsonElement> values,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return PatchCustomProfileAttributeValuesAsync(Routes.CustomProfileAttributes + "/values", values, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IDictionary<string, JsonElement>> PatchUserCustomProfileAttributesAsync(string userId,
            IReadOnlyDictionary<string, JsonElement> values, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return PatchCustomProfileAttributeValuesAsync(UserCustomProfileAttributesRoute(userId), values, cancellationToken);
        }

        private Task<IDictionary<string, JsonElement>> PatchCustomProfileAttributeValuesAsync(string route,
            IReadOnlyDictionary<string, JsonElement> values, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ValidatePropertyValuePatch(values, cancellationToken);
            return SendRequestAsync<IDictionary<string, JsonElement>>(new HttpMethod("PATCH"), route,
                JsonSerializer.SerializeToElement(values), cancellationToken);
        }

        private static string UserCustomProfileAttributesRoute(string userId)
        {
            return Routes.Users + "/" + EscapeReadIdentifier(userId, nameof(userId)) + "/custom_profile_attributes";
        }
    }
}
