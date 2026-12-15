using Mattermost.Models.PropertySystem;
using System.Collections.Generic;
using System.Text.Json;
using System.Threading;
using System.Threading.Tasks;

namespace Mattermost
{
    /// <summary>Property field and value operations. Availability depends on the property group, server features and permissions.</summary>
    public interface IMattermostPropertiesClient
    {
        /// <summary>List fields for one object type in a property group. Specify a channel, team, or exact scope.</summary>
        Task<IList<PropertyField>> GetPropertyFieldsAsync(string groupName, string objectType, PropertyFieldQuery query,
            CancellationToken cancellationToken = default);

        /// <summary>Search property fields across the supplied object types in the specified scope.</summary>
        Task<IList<PropertyField>> SearchPropertyFieldsAsync(string groupName, IEnumerable<string> objectTypes, PropertyFieldQuery query,
            CancellationToken cancellationToken = default);

        /// <summary>Create a field in the named group for the specified object type. The server assigns its identifier and timestamps.</summary>
        Task<PropertyField> CreatePropertyFieldAsync(string groupName, string objectType, PropertyField field,
            CancellationToken cancellationToken = default);

        /// <summary>Change selected property field settings. Null patch properties are omitted.</summary>
        Task<PropertyField> PatchPropertyFieldAsync(string groupName, string objectType, string fieldId, PropertyFieldPatch patch,
            CancellationToken cancellationToken = default);

        /// <summary>Delete a property field in the named group and object type.</summary>
        Task DeletePropertyFieldAsync(string groupName, string objectType, string fieldId, CancellationToken cancellationToken = default);

        /// <summary>List field options in creation order. Use both returned cursor values while HasMore is true. Since is not supported.</summary>
        Task<PropertyFieldOptionPage> GetPropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            PropertyPageOptions? page = null, CancellationToken cancellationToken = default);

        /// <summary>Add 1–200 named options. The server assigns their identifiers.</summary>
        Task<IList<PropertyFieldOption>> CreatePropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<PropertyFieldOption> options, CancellationToken cancellationToken = default);

        /// <summary>Update 1–200 options by ID. Include each name. Omitted colors, attributes and parents stay unchanged.</summary>
        Task<IList<PropertyFieldOption>> PatchPropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<PropertyFieldOption> options, CancellationToken cancellationToken = default);

        /// <summary>Delete 1–200 options from a field by identifier in one request.</summary>
        Task DeletePropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<string> optionIds, CancellationToken cancellationToken = default);

        /// <summary>Search system-wide attributes by name, source and resource type (user, channel or post). Omit filters to list all visible rows.</summary>
        Task<GlobalAttributeListing> SearchGlobalAttributesAsync(string? term = null, string? source = null, string? resourceType = null,
            CancellationToken cancellationToken = default);

        /// <summary>Preview how many channels would need a value for a new global channel attribute.</summary>
        Task<ChannelAttributeComplianceSummary> GetNewChannelAttributeComplianceSummaryAsync(CancellationToken cancellationToken = default);

        /// <summary>Count channels missing a global channel attribute and preview the notification to administrators.</summary>
        Task<ChannelAttributeComplianceSummary> GetChannelAttributeComplianceSummaryAsync(string fieldId, CancellationToken cancellationToken = default);

        /// <summary>List channels missing a value for a global channel attribute, including their administrators.</summary>
        Task<ChannelsMissingAttributeValuePage> GetChannelsMissingAttributeValueAsync(string fieldId, int page = 0, int perPage = 60,
            CancellationToken cancellationToken = default);

        /// <summary>Queue direct messages to channel administrators about a missing global channel attribute. Requires system management permission.</summary>
        Task<ChannelAttributeNotifyResult> NotifyChannelAdminsOfMissingAttributeAsync(string fieldId, CancellationToken cancellationToken = default);

        /// <summary>List property values attached to a non-system object.</summary>
        Task<IList<PropertyValue>> GetPropertyValuesAsync(string groupName, string objectType, string targetId,
            PropertyPageOptions? page = null, CancellationToken cancellationToken = default);

        /// <summary>List system-level property values in a group.</summary>
        Task<IList<PropertyValue>> GetSystemPropertyValuesAsync(string groupName, PropertyPageOptions? page = null,
            CancellationToken cancellationToken = default);

        /// <summary>Set selected property values for a non-system object using field IDs as keys. Unlisted fields are left unchanged.</summary>
        Task<IList<PropertyValue>> PatchPropertyValuesAsync(string groupName, string objectType, string targetId,
            IReadOnlyDictionary<string, JsonElement> values, CancellationToken cancellationToken = default);

        /// <summary>Set selected system-level property values using field IDs as keys. Unlisted fields are left unchanged.</summary>
        Task<IList<PropertyValue>> PatchSystemPropertyValuesAsync(string groupName, IReadOnlyDictionary<string, JsonElement> values,
            CancellationToken cancellationToken = default);
    }
}
