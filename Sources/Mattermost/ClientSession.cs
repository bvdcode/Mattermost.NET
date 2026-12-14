using Mattermost.Models.Users;

namespace Mattermost
{
    internal class ClientSession
    {
        internal User User { get; }
        internal string Token { get; }

        internal ClientSession(User user, string token)
        {
            User = user.MemberwiseClone();
            Token = token;
        }
    }
}
