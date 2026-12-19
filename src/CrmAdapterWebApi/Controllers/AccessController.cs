using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Controllers
{
    [ApiController]
    [Route("access")]
    [AccessExceptionFilter]
    public class AccessController(AccessService access) : ControllerBase
    {
        [HttpPost("signin")]
        [AllowAnonymous]
        [EnableRateLimiting(AccessServiceCollectionExtensions.AnonymousRateLimitPolicy)]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public async Task<ActionResult<CurrentUserDto>> SignIn([FromBody] SignInRequest request)
        {
            var user = await access.SignInAsync(request.Email ?? string.Empty, request.Password ?? string.Empty);
            if (user is null)
            {
                return Problem(statusCode: StatusCodes.Status401Unauthorized, title: "The email or the password is not correct.");
            }

            return await StartSessionAsync(user);
        }

        [HttpPost("signout")]
        [AllowAnonymous]
        [ProducesResponseType(204)]
        public async Task<IActionResult> SignOutSession()
        {
            await HttpContext.SignOutAsync();
            return NoContent();
        }

        [HttpGet("me")]
        [ProducesResponseType(200)]
        [ProducesResponseType(401)]
        public ActionResult<CurrentUserDto> Me() => AccessClaims.ToCurrentUser(User);

        [HttpGet("links/{token}")]
        [AllowAnonymous]
        [EnableRateLimiting(AccessServiceCollectionExtensions.AnonymousRateLimitPolicy)]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<AccessLinkInfoDto>> GetLink(string token)
        {
            var user = await access.FindByLinkAsync(token);
            if (user?.Link is null)
            {
                return NotFound();
            }

            return new AccessLinkInfoDto(user.Link.Kind, user.Email, user.Role, user.InvitedBy);
        }

        [HttpPost("invitations/accept")]
        [AllowAnonymous]
        [EnableRateLimiting(AccessServiceCollectionExtensions.AnonymousRateLimitPolicy)]
        [ProducesResponseType(200)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<ActionResult<CurrentUserDto>> AcceptInvitation([FromBody] AcceptInvitationRequest request)
        {
            var user = await access.AcceptInvitationAsync(request.Token ?? string.Empty, request.Name ?? string.Empty, request.Password ?? string.Empty);
            return await StartSessionAsync(user);
        }

        [HttpPost("resets/complete")]
        [AllowAnonymous]
        [EnableRateLimiting(AccessServiceCollectionExtensions.AnonymousRateLimitPolicy)]
        [ProducesResponseType(204)]
        [ProducesResponseType(400)]
        [ProducesResponseType(404)]
        public async Task<IActionResult> CompleteReset([FromBody] CompleteResetRequest request)
        {
            await access.ResetPasswordAsync(request.Token ?? string.Empty, request.Password ?? string.Empty);
            return NoContent();
        }

        private async Task<CurrentUserDto> StartSessionAsync(User user)
        {
            var principal = AccessClaims.CreatePrincipal(user);
            await HttpContext.SignInAsync(principal);
            return AccessClaims.ToCurrentUser(principal);
        }
    }
}
