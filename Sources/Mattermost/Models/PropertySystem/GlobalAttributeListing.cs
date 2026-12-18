using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.PropertySystem
{
    /// <summary>Global attributes matching the requested filters.</summary>
    public class GlobalAttributeListing
    {
        /// <summary>Matching templates and standalone fields in display order.</summary>
        [JsonPropertyName("rows")]
        public IList<GlobalAttribute> Rows { get; set; } = new List<GlobalAttribute>();
    }
}
