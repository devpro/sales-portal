using System.Security.Cryptography;
using System.Text;
using Microsoft.AspNetCore.WebUtilities;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public static class AccessTokens
    {
        public static string Create() => WebEncoders.Base64UrlEncode(RandomNumberGenerator.GetBytes(32));

        // uses a plain hash, because the token is random and long, so no salt or slow hash is needed
        public static string Hash(string token) => Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(token)));
    }
}
