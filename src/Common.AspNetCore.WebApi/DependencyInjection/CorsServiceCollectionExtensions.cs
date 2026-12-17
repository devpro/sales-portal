using System.Collections.Generic;
using Microsoft.Extensions.DependencyInjection;

namespace Devpro.Common.AspNetCore.WebApi.DependencyInjection
{
    public static class CorsServiceCollectionExtensions
    {
        public static IServiceCollection AddCors(this IServiceCollection services, string policyName, List<string> allowedOrigins)
        {
            services.AddCors(options =>
            {
                options.AddPolicy(
                    policyName,
                    builder =>
                    {
                        builder
                            .WithOrigins(allowedOrigins.ToArray())
                            .AllowAnyHeader()
                            .AllowAnyMethod()
                            // lets a web app send its session cookie, from the listed origins only
                            .AllowCredentials();
                    });
            });

            return services;
        }
    }
}
