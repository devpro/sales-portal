using System.Security.Claims;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.Cookies;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public static class AccessClaims
    {
        private const string SecurityStampType = "security_stamp";

        public static ClaimsPrincipal CreatePrincipal(User user)
        {
            var identity = new ClaimsIdentity(
                [
                    new Claim(ClaimTypes.NameIdentifier, user.Id.ToString()),
                    new Claim(ClaimTypes.Name, user.Name),
                    new Claim(ClaimTypes.Email, user.Email),
                    new Claim(ClaimTypes.Role, user.Role.ToString()),
                    new Claim(SecurityStampType, user.SecurityStamp)
                ],
                CookieAuthenticationDefaults.AuthenticationScheme,
                ClaimTypes.Name,
                ClaimTypes.Role);
            return new ClaimsPrincipal(identity);
        }

        public static CurrentUserDto ToCurrentUser(ClaimsPrincipal principal)
        {
            return new CurrentUserDto(
                principal.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.Email) ?? string.Empty,
                principal.FindFirstValue(ClaimTypes.Name) ?? string.Empty,
                Enum.TryParse<UserRole>(principal.FindFirstValue(ClaimTypes.Role), out var role) ? role : UserRole.User);
        }

        /// <summary>
        /// Checks the session against the stored user on each call, so that a reset, a role change or the end of the access applies at once.
        /// </summary>
        public static async Task ValidateAsync(CookieValidatePrincipalContext context)
        {
            var principal = context.Principal;
            var userId = principal?.FindFirstValue(ClaimTypes.NameIdentifier);
            var stamp = principal?.FindFirstValue(SecurityStampType);
            var access = context.HttpContext.RequestServices.GetRequiredService<AccessService>();
            var user = userId is null || stamp is null ? null : await access.FindSessionUserAsync(userId, stamp);
            if (user is null)
            {
                context.RejectPrincipal();
                await context.HttpContext.SignOutAsync(CookieAuthenticationDefaults.AuthenticationScheme);
                return;
            }

            if (principal!.FindFirstValue(ClaimTypes.Role) != user.Role.ToString() || principal!.FindFirstValue(ClaimTypes.Name) != user.Name)
            {
                context.ReplacePrincipal(CreatePrincipal(user));
                context.ShouldRenew = true;
            }
        }
    }
}
