using System;

namespace Mattermost.Models.Users
{
    /// <summary>The authenticated user and the browser redirect returned by a successful Cloud sign-in.</summary>
    public class CwsLoginResult
    {
        /// <summary>Profile of the user authenticated by the Cloud sign-in.</summary>
        public User User { get; set; } = null!;

        /// <summary>Destination suggested by Mattermost. The SDK did not follow it.</summary>
        public Uri? RedirectLocation { get; set; }
    }
}
