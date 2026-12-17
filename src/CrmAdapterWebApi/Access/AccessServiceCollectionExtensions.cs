using Devpro.Common.MongoDb;
using Microsoft.AspNetCore.Authentication.Cookies;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public static class AccessServiceCollectionExtensions
    {
        public const string AnonymousRateLimitPolicy = "anonymous-access";

        public const string SessionCookieName = "SalesPortal.Session";

        public static IServiceCollection AddAccess(this IServiceCollection services, MongoDbConfiguration mongoDbConfiguration, AccessOptions options)
        {
            services.AddSingleton(mongoDbConfiguration);
            services.TryAddSingleton<IMongoClientFactory, DefaultMongoClientFactory>();
            services.TryAddSingleton<IUserRepository, UserRepository>();
            services.TryAddSingleton(TimeProvider.System);
            services.TryAddSingleton<IPasswordHasher<User>, PasswordHasher<User>>();
            services.AddSingleton(options);
            services.AddSingleton<AccessService>();
            services.AddHostedService<InitialAdminService>();

            services
                .AddAuthentication(CookieAuthenticationDefaults.AuthenticationScheme)
                .AddCookie(cookie =>
                {
                    cookie.Cookie.Name = SessionCookieName;
                    cookie.Cookie.HttpOnly = true;
                    // Lax still sends the cookie from the web app, which runs on the same site, and blocks the calls of other sites
                    cookie.Cookie.SameSite = SameSiteMode.Lax;
                    cookie.Cookie.SecurePolicy = CookieSecurePolicy.SameAsRequest;
                    cookie.ExpireTimeSpan = options.SessionLifetime;
                    cookie.SlidingExpiration = true;
                    // answers with a status, because a Web API has no sign-in page to redirect to
                    cookie.Events.OnRedirectToLogin = context => SetStatus(context.Response, StatusCodes.Status401Unauthorized);
                    cookie.Events.OnRedirectToAccessDenied = context => SetStatus(context.Response, StatusCodes.Status403Forbidden);
                    cookie.Events.OnValidatePrincipal = AccessClaims.ValidateAsync;
                });

            // protects every endpoint by default, so that a new controller cannot be public by mistake
            services.AddAuthorizationBuilder().SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

            services.AddRateLimiter(limiter =>
            {
                limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
                limiter.AddFixedWindowLimiter(AnonymousRateLimitPolicy, window =>
                {
                    window.PermitLimit = options.AnonymousCallsPerMinute;
                    window.Window = TimeSpan.FromMinutes(1);
                    window.QueueLimit = 0;
                });
            });

            return services;
        }

        private static Task SetStatus(HttpResponse response, int statusCode)
        {
            response.StatusCode = statusCode;
            return Task.CompletedTask;
        }
    }
}
