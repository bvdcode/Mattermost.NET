using System.Collections.Generic;
using System.Text.Json.Serialization;

namespace Mattermost.Models.Ldap
{
    /// <summary>A filter or attribute diagnostic reported by the LDAP server test.</summary>
    public class LdapDiagnosticResult
    {
        /// <summary>The tested filter or attribute name.</summary>
        [JsonPropertyName("test_name")]
        public string TestName { get; set; } = string.Empty;

        /// <summary>The configured value that was tested.</summary>
        [JsonPropertyName("test_value")]
        public string TestValue { get; set; } = string.Empty;

        /// <summary>The number of entries tested.</summary>
        [JsonPropertyName("total_count")]
        public int TotalCount { get; set; }

        /// <summary>The number of entries that had the requested attribute value.</summary>
        [JsonPropertyName("entries_with_value")]
        public int EntriesWithValue { get; set; }

        /// <summary>An optional diagnostic message.</summary>
        [JsonPropertyName("message")]
        public string? Message { get; set; }

        /// <summary>The diagnostic error, or an empty string when there was no error.</summary>
        [JsonPropertyName("error")]
        public string Error { get; set; } = string.Empty;

        /// <summary>Sample entries, when returned by the diagnostic.</summary>
        [JsonPropertyName("sample_results")]
        public IList<LdapSampleEntry>? SampleResults { get; set; }
    }
}
