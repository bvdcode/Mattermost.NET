using System.Text.Json.Serialization;

namespace Mattermost.Models.Licensing
{
    /// <summary>Customer information included in the server's license response.</summary>
    public class LicenseCustomer
    {
        /// <summary>Customer identifier.</summary>
        [JsonPropertyName("id")]
        public string Id { get; set; } = string.Empty;

        /// <summary>Customer name.</summary>
        [JsonPropertyName("name")]
        public string Name { get; set; } = string.Empty;

        /// <summary>Customer email address.</summary>
        [JsonPropertyName("email")]
        public string Email { get; set; } = string.Empty;

        /// <summary>Customer company name.</summary>
        [JsonPropertyName("company")]
        public string Company { get; set; } = string.Empty;
    }
}
