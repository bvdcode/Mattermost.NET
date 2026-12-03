using Mattermost.Models.PropertySystem;
using System;
using System.Collections.Generic;
using System.Globalization;

namespace Mattermost
{
    public partial class MattermostClient
    {
        private static Dictionary<string, object> BuildPropertyFieldQuery(PropertyFieldQuery query)
        {
            if (query is null) { throw new ArgumentNullException(nameof(query)); }
            Dictionary<string, object> parameters = BuildPropertyPageQuery(query);

            AddPropertyFilter(parameters, "channel_id", query.ChannelId);
            AddPropertyFilter(parameters, "team_id", query.TeamId);
            AddPropertyFilter(parameters, "target_type", query.TargetType);
            AddPropertyFilter(parameters, "target_id", query.TargetId);
            bool hierarchical = parameters.ContainsKey("channel_id") || parameters.ContainsKey("team_id");
            bool exact = parameters.ContainsKey("target_type");
            if (hierarchical && (exact || parameters.ContainsKey("target_id")))
            {
                throw new ArgumentException("Channel or team filters cannot be combined with an exact scope.", nameof(query));
            }
            if (!hierarchical && !exact)
            {
                throw new ArgumentException("Specify a channel, team, or target type.", nameof(query));
            }
            return parameters;
        }

        private static Dictionary<string, object> BuildPropertyPageQuery(PropertyPageOptions? page)
        {
            Dictionary<string, object> parameters = new Dictionary<string, object>();
            if (page is null) { return parameters; }
            if (page.Since < 0) { throw new ArgumentOutOfRangeException(nameof(page), "Since cannot be negative."); }
            if (page.PerPage <= 0) { throw new ArgumentOutOfRangeException(nameof(page), "Page size must be positive."); }
            if (page.PerPage is int limit) { parameters.Add("per_page", limit); }
            if (page.Since > 0) { parameters.Add("since", page.Since); }
            AddPropertyCursor(parameters, page);
            return parameters;
        }

        private static void AddPropertyCursor(Dictionary<string, object> parameters, PropertyPageOptions page)
        {
            if (page.CursorId is null && !page.CursorTimestamp.HasValue) { return; }
            if (string.IsNullOrWhiteSpace(page.CursorId) || !page.CursorTimestamp.HasValue || page.CursorTimestamp.Value <= 0)
            {
                throw new ArgumentException("Specify a cursor identifier and its positive timestamp together.", nameof(page));
            }
            parameters.Add("cursor_id", page.CursorId!.Trim());
            parameters.Add(page.Since > 0 ? "cursor_update_at" : "cursor_create_at", page.CursorTimestamp.Value);
        }

        private static void AddPropertyFilter(Dictionary<string, object> parameters, string key, string? value)
        {
            if (!string.IsNullOrWhiteSpace(value)) { parameters.Add(key, value!.Trim()); }
        }

        private static string AppendPropertyQuery(string route, Dictionary<string, object> parameters)
        {
            if (parameters.Count == 0) { return route; }
            List<string> parts = new List<string>(parameters.Count);
            foreach (KeyValuePair<string, object> parameter in parameters)
            {
                string value = Convert.ToString(parameter.Value, CultureInfo.InvariantCulture)!;
                parts.Add(parameter.Key + "=" + Uri.EscapeDataString(value));
            }
            return route + "?" + string.Join("&", parts);
        }
    }
}
