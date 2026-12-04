using System.Text.Json.Serialization;

namespace Mattermost.Models.Cloud
{
    /// <summary>A native Cloud billing or company address.</summary>
    public class CloudAddress
    {
        /// <summary>City or locality.</summary>
        [JsonPropertyName("city")]
        public string City { get; set; } = string.Empty;

        /// <summary>Native country code.</summary>
        [JsonPropertyName("country")]
        public string Country { get; set; } = string.Empty;

        /// <summary>First address line.</summary>
        [JsonPropertyName("line1")]
        public string Line1 { get; set; } = string.Empty;

        /// <summary>Second address line.</summary>
        [JsonPropertyName("line2")]
        public string Line2 { get; set; } = string.Empty;

        /// <summary>Postal code.</summary>
        [JsonPropertyName("postal_code")]
        public string PostalCode { get; set; } = string.Empty;

        /// <summary>State or region.</summary>
        [JsonPropertyName("state")]
        public string State { get; set; } = string.Empty;
    }
}
