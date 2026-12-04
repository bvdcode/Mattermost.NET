namespace Mattermost.Models.Licensing
{
    /// <summary>Company and contact details for requesting a Mattermost trial license.</summary>
    public class TrialLicenseContact
    {
        /// <summary>Contact's name.</summary>
        public string Name { get; set; } = string.Empty;

        /// <summary>Contact's business email address.</summary>
        public string Email { get; set; } = string.Empty;

        /// <summary>Company name.</summary>
        public string CompanyName { get; set; } = string.Empty;

        /// <summary>Company country in the format accepted by the licensing service.</summary>
        public string CompanyCountry { get; set; } = string.Empty;

        /// <summary>Company size in the format accepted by the licensing service.</summary>
        public string CompanySize { get; set; } = string.Empty;
    }
}
