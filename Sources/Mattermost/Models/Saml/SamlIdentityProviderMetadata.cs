using System.Text.Json.Serialization;

namespace Mattermost.Models.Saml
{
    /// <summary>Identity provider metadata interpreted by Mattermost.</summary>
    public class SamlIdentityProviderMetadata
    {
        /// <summary>The identity provider entity descriptor identifier.</summary>
        [JsonPropertyName("idp_descriptor_url")]
        public string DescriptorUrl { get; set; } = string.Empty;

        /// <summary>The identity provider's SAML single sign-on URL.</summary>
        [JsonPropertyName("idp_url")]
        public string Url { get; set; } = string.Empty;

        /// <summary>The identity provider's public certificate as returned in the metadata.</summary>
        [JsonPropertyName("idp_public_certificate")]
        public string PublicCertificate { get; set; } = string.Empty;
    }
}
