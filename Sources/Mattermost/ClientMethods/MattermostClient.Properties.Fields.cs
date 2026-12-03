using Mattermost.Constants;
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
        /// <inheritdoc />
        public Task<IList<PropertyField>> GetPropertyFieldsAsync(string groupName, string objectType, PropertyFieldQuery query,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyFieldsRoute(groupName, objectType);
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync<IList<PropertyField>>(HttpMethod.Get, AppendPropertyQuery(route, BuildPropertyFieldQuery(query)),
                cancellationToken: cancellationToken, nullResultFactory: () => new List<PropertyField>());
        }

        /// <inheritdoc />
        public Task<IList<PropertyField>> SearchPropertyFieldsAsync(string groupName, IEnumerable<string> objectTypes,
            PropertyFieldQuery query, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyGroupRoute(groupName) + "/fields/search";
            cancellationToken.ThrowIfCancellationRequested();
            if (objectTypes is null) { throw new ArgumentNullException(nameof(objectTypes)); }
            List<string> types = new List<string>();
            foreach (string type in objectTypes)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(type)) { throw new ArgumentException("Object types cannot be blank.", nameof(objectTypes)); }
                types.Add(type.Trim());
            }
            if (types.Count == 0) { throw new ArgumentException("Specify at least one object type.", nameof(objectTypes)); }

            Dictionary<string, object> body = BuildPropertyFieldQuery(query);
            body.Add("object_types", types);
            return SendRequestAsync<IList<PropertyField>>(HttpMethod.Post, route, body, cancellationToken,
                nullResultFactory: () => new List<PropertyField>());
        }

        /// <inheritdoc />
        public Task<PropertyField> CreatePropertyFieldAsync(string groupName, string objectType, PropertyField field,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyFieldsRoute(groupName, objectType);
            cancellationToken.ThrowIfCancellationRequested();
            Dictionary<string, object> body = BuildPropertyFieldPayload(field);
            AddPropertyFilter(body, "target_type", field.TargetType);
            AddPropertyFilter(body, "target_id", field.TargetId);
            return SendRequestAsync<PropertyField>(HttpMethod.Post, route, JsonSerializer.SerializeToElement(body), cancellationToken);
        }

        /// <inheritdoc />
        public Task<PropertyField> PatchPropertyFieldAsync(string groupName, string objectType, string fieldId, PropertyFieldPatch patch,
            CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyFieldsRoute(groupName, objectType) + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId));
            cancellationToken.ThrowIfCancellationRequested();
            return PatchPropertyFieldCoreAsync(route, patch, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeletePropertyFieldAsync(string groupName, string objectType, string fieldId, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyFieldsRoute(groupName, objectType) + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId));
            cancellationToken.ThrowIfCancellationRequested();
            return SendRequestAsync(HttpMethod.Delete, route, cancellationToken: cancellationToken);
        }

        private Task<PropertyField> PatchPropertyFieldCoreAsync(string route, PropertyFieldPatch patch, CancellationToken cancellationToken)
        {
            if (patch is null) { throw new ArgumentNullException(nameof(patch)); }
            return SendRequestAsync<PropertyField>(new HttpMethod("PATCH"), route, JsonSerializer.SerializeToElement(patch), cancellationToken);
        }

        private static Dictionary<string, object> BuildPropertyFieldPayload(PropertyField field)
        {
            if (field is null) { throw new ArgumentNullException(nameof(field)); }
            if (string.IsNullOrWhiteSpace(field.Name)) { throw new ArgumentException("A field name is required.", nameof(field)); }
            if (string.IsNullOrWhiteSpace(field.Type) && string.IsNullOrWhiteSpace(field.LinkedFieldId))
            {
                throw new ArgumentException("A field type or source template is required.", nameof(field));
            }

            Dictionary<string, object> body = new Dictionary<string, object> { ["name"] = field.Name.Trim() };
            AddPropertyFilter(body, "type", field.Type);
            if (field.Attributes is object) { body.Add("attrs", field.Attributes); }
            AddPropertyFilter(body, "linked_field_id", field.LinkedFieldId);
            AddPropertyFilter(body, "permission_field", field.PermissionField);
            AddPropertyFilter(body, "permission_values", field.PermissionValues);
            AddPropertyFilter(body, "permission_options", field.PermissionOptions);
            return body;
        }

        private static string PropertyGroupRoute(string groupName)
        {
            return Routes.PropertyGroups + "/" + EscapeReadIdentifier(groupName, nameof(groupName));
        }

        private static string PropertyFieldsRoute(string groupName, string objectType)
        {
            return PropertyGroupRoute(groupName) + "/" + EscapeReadIdentifier(objectType, nameof(objectType)) + "/fields";
        }
    }
}
