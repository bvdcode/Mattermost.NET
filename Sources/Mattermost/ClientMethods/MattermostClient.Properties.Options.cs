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
        private const int MaxPropertyFieldOptions = 200;

        /// <inheritdoc />
        public Task<PropertyFieldOptionPage> GetPropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            PropertyPageOptions? page = null, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyOptionsRoute(groupName, objectType, fieldId);
            cancellationToken.ThrowIfCancellationRequested();
            if (page is object && page.Since != 0)
            {
                throw new ArgumentException("Field options support only creation-time cursors.", nameof(page));
            }
            if (page?.PerPage > MaxPropertyFieldOptions) { throw new ArgumentOutOfRangeException(nameof(page)); }
            return SendRequestAsync<PropertyFieldOptionPage>(HttpMethod.Get, AppendPropertyQuery(route, BuildPropertyPageQuery(page)),
                cancellationToken: cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<PropertyFieldOption>> CreatePropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<PropertyFieldOption> options, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return WritePropertyFieldOptionsAsync(HttpMethod.Post, PropertyOptionsRoute(groupName, objectType, fieldId), options, cancellationToken);
        }

        /// <inheritdoc />
        public Task<IList<PropertyFieldOption>> PatchPropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<PropertyFieldOption> options, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            return WritePropertyFieldOptionsAsync(new HttpMethod("PATCH"), PropertyOptionsRoute(groupName, objectType, fieldId), options, cancellationToken);
        }

        /// <inheritdoc />
        public Task DeletePropertyFieldOptionsAsync(string groupName, string objectType, string fieldId,
            IReadOnlyCollection<string> optionIds, CancellationToken cancellationToken = default)
        {
            CheckDisposed();
            string route = PropertyOptionsRoute(groupName, objectType, fieldId);
            cancellationToken.ThrowIfCancellationRequested();
            if (optionIds is null) { throw new ArgumentNullException(nameof(optionIds)); }
            ValidatePropertyOptionCount(optionIds.Count, nameof(optionIds));
            List<string> ids = new List<string>(optionIds.Count);
            foreach (string id in optionIds)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (string.IsNullOrWhiteSpace(id)) { throw new ArgumentException("An option ID is required.", nameof(optionIds)); }
                ids.Add(id);
            }
            return SendRequestAsync(HttpMethod.Delete, route, ids, cancellationToken);
        }

        private Task<IList<PropertyFieldOption>> WritePropertyFieldOptionsAsync(HttpMethod method, string route,
            IReadOnlyCollection<PropertyFieldOption> options, CancellationToken cancellationToken)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (options is null) { throw new ArgumentNullException(nameof(options)); }
            ValidatePropertyOptionCount(options.Count, nameof(options));
            List<Dictionary<string, object>> body = new List<Dictionary<string, object>>(options.Count);
            foreach (PropertyFieldOption option in options)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (option is null || string.IsNullOrWhiteSpace(option.Name))
                {
                    throw new ArgumentException("Every option needs a name.", nameof(options));
                }
                Dictionary<string, object> item = new Dictionary<string, object> { ["name"] = option.Name };
                if (method != HttpMethod.Post)
                {
                    if (string.IsNullOrWhiteSpace(option.Id)) { throw new ArgumentException("An option ID is required.", nameof(options)); }
                    item.Add("id", option.Id);
                }
                if (option.Color is object) { item.Add("color", option.Color); }
                if (option.Attributes is object) { item.Add("attrs", option.Attributes); }
                if (option.Parents is object) { item.Add("parents", option.Parents); }
                body.Add(item);
            }
            return SendRequestAsync<IList<PropertyFieldOption>>(method, route, JsonSerializer.SerializeToElement(body), cancellationToken);
        }

        private static void ValidatePropertyOptionCount(int count, string parameterName)
        {
            if (count < 1 || count > MaxPropertyFieldOptions)
            {
                throw new ArgumentOutOfRangeException(parameterName, $"Specify between 1 and {MaxPropertyFieldOptions} options.");
            }
        }

        private static string PropertyOptionsRoute(string groupName, string objectType, string fieldId)
        {
            return PropertyFieldsRoute(groupName, objectType) + "/" + EscapeReadIdentifier(fieldId, nameof(fieldId)) + "/options";
        }
    }
}
