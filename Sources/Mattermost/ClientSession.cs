using Mattermost.Models.Users;

namespace Mattermost
{
    internal class ClientSession
    {
        private volatile User _user;

        internal User User => _user;
        internal string Token { get; }

        internal ClientSession(User user, string token)
        {
            _user = user.MemberwiseClone();
            Token = token;
        }

        internal void UpdateProfile(User user)
        {
            if (user.UpdatedAtUnixTimestamp >= _user.UpdatedAtUnixTimestamp)
            {
                _user = user.MemberwiseClone();
            }
        }
    }
}
