using System.Security.Claims;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Controllers
{
    [ApiController]
    [Route("users")]
    [Authorize(Roles = nameof(UserRole.Admin))]
    [AccessExceptionFilter]
    public class UserController(AccessService access, TimeProvider timeProvider) : ControllerBase
    {
        private string ActorId => User.FindFirstValue(ClaimTypes.NameIdentifier) ?? string.Empty;

        [HttpGet]
        [ProducesResponseType(200)]
        public async Task<ActionResult<List<UserDto>>> Get()
        {
            var users = await access.FindAllAsync();
            return users.OrderBy(x => string.IsNullOrEmpty(x.Name) ? x.Email : x.Name, StringComparer.OrdinalIgnoreCase).Select(ToDto).ToList();
        }

        [HttpPost]
        [ProducesResponseType(201)]
        [ProducesResponseType(400)]
        [ProducesResponseType(409)]
        public async Task<ActionResult<AccessLinkDto>> Invite([FromBody] InvitationRequest request)
        {
            var (_, link) = await access.InviteAsync(request.Email ?? string.Empty, request.Role, User.Identity?.Name ?? string.Empty);
            return StatusCode(StatusCodes.Status201Created, link);
        }

        [HttpPost("{id}/links")]
        [ProducesResponseType(200)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<ActionResult<AccessLinkDto>> CreateLink(string id) => await access.CreateLinkAsync(id);

        [HttpPut("{id}/role")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> ChangeRole(string id, [FromBody] RoleChangeRequest request)
        {
            await access.ChangeRoleAsync(ActorId, id, request.Role);
            return NoContent();
        }

        [HttpPut("{id}/access")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> ChangeAccess(string id, [FromBody] AccessChangeRequest request)
        {
            await access.SetAccessAsync(ActorId, id, request.IsEnabled);
            return NoContent();
        }

        [HttpDelete("{id}")]
        [ProducesResponseType(204)]
        [ProducesResponseType(404)]
        [ProducesResponseType(409)]
        public async Task<IActionResult> RevokeInvitation(string id)
        {
            await access.RevokeInvitationAsync(id);
            return NoContent();
        }

        private UserDto ToDto(User user) => new(user.Id.ToString(), user.Email, user.Name, user.Role, user.Status, user.LastSignInAt, user.Link?.ExpiresAt, user.LockedUntil > timeProvider.GetUtcNow() ? user.LockedUntil : null);
    }
}
