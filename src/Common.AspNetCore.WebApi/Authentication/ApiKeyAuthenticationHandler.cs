using System;
using System.Security.Claims;
using System.Security.Cryptography;
using System.Text;
using System.Text.Encodings.Web;
using System.Threading.Tasks;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;

namespace Devpro.Common.AspNetCore.WebApi.Authentication
{
    public class ApiKeyAuthenticationOptions : AuthenticationSchemeOptions
    {
        public string ApiKey { get; set; } = string.Empty;
    }

    /// <summary>
    /// Accepts the calls of another service that sends the shared key in a header.
    /// </summary>
    public class ApiKeyAuthenticationHandler(IOptionsMonitor<ApiKeyAuthenticationOptions> options, ILoggerFactory logger, UrlEncoder encoder)
        : AuthenticationHandler<ApiKeyAuthenticationOptions>(options, logger, encoder)
    {
        public const string SchemeName = "ApiKey";

        public const string HeaderName = "X-Api-Key";

        protected override Task<AuthenticateResult> HandleAuthenticateAsync()
        {
            if (!Request.Headers.TryGetValue(HeaderName, out var values))
            {
                return Task.FromResult(AuthenticateResult.NoResult());
            }

            // compares in a constant time, so that the response time tells nothing about the key
            var isValid = CryptographicOperations.FixedTimeEquals(Encoding.UTF8.GetBytes(values.ToString()), Encoding.UTF8.GetBytes(Options.ApiKey));
            if (!isValid)
            {
                return Task.FromResult(AuthenticateResult.Fail("The API key is not valid."));
            }

            var identity = new ClaimsIdentity([new Claim(ClaimTypes.Name, "service")], SchemeName);
            return Task.FromResult(AuthenticateResult.Success(new AuthenticationTicket(new ClaimsPrincipal(identity), SchemeName)));
        }
    }
}
