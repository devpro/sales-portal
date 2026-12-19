using System;
using Microsoft.AspNetCore.Authorization;
using Microsoft.Extensions.DependencyInjection;

namespace Devpro.Common.AspNetCore.WebApi.Authentication
{
    public static class ApiKeyServiceCollectionExtensions
    {
        /// <summary>
        /// Requires the key on every endpoint that does not allow anonymous calls.
        /// </summary>
        public static IServiceCollection AddApiKeyAuthentication(this IServiceCollection services, string apiKey)
        {
            if (string.IsNullOrEmpty(apiKey))
            {
                // refuses to start, so that a missing setting cannot leave the API open
                throw new InvalidOperationException("The setting Authentication:ApiKey is required.");
            }

            services
                .AddAuthentication(ApiKeyAuthenticationHandler.SchemeName)
                .AddScheme<ApiKeyAuthenticationOptions, ApiKeyAuthenticationHandler>(ApiKeyAuthenticationHandler.SchemeName, options => options.ApiKey = apiKey);
            services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            return services;
        }
    }
}
