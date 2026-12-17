using System.Security.Claims;
using AwesomeAssertions;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.CrmAdapterWebApi.Controllers;
using Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Controllers
{
    [Trait("Category", "UnitTests")]
    public class UserControllerTest
    {
        private const string Password = "correct horse battery";

        private readonly FixedTimeProvider _time = new();

        private readonly AccessService _access;

        private readonly UserController _controller;

        private User _admin = default!;

        public UserControllerTest()
        {
            _access = new AccessService(new InMemoryUserRepository(), new PasswordHasher<User>(), _time, new AccessOptions(), NullLogger<AccessService>.Instance);
            _controller = new UserController(_access, _time);
        }

        [Fact]
        public async Task Get_SortsTheUsersByName_OrByEmailForAnInvitation()
        {
            await SignInAsAdminAsync();
            await _controller.Invite(new InvitationRequest("bob@example.com", UserRole.User));

            var users = (await _controller.Get()).Value!;

            users.Select(x => x.Email).Should().Equal("ada@example.com", "bob@example.com");
            users[1].Status.Should().Be(UserStatus.Invited);
            users[1].LinkExpiresAt.Should().Be(_time.GetUtcNow().AddHours(72));
            users[1].LockedUntil.Should().BeNull();
        }

        [Fact]
        public async Task Get_ShowsTheLockOnlyWhileItLasts()
        {
            await SignInAsAdminAsync();
            for (var i = 0; i < 5; i++)
            {
                await _access.SignInAsync("ada@example.com", "a wrong password");
            }

            (await _controller.Get()).Value!.Single().LockedUntil.Should().Be(_time.GetUtcNow().AddMinutes(15));

            _time.Now = _time.Now.AddMinutes(16);

            (await _controller.Get()).Value!.Single().LockedUntil.Should().BeNull();
        }

        [Fact]
        public async Task Invite_AnswersCreatedWithTheLink()
        {
            await SignInAsAdminAsync();

            var result = await _controller.Invite(new InvitationRequest("bob@example.com", UserRole.Admin));

            var created = result.Result.Should().BeOfType<ObjectResult>().Subject;
            created.StatusCode.Should().Be(StatusCodes.Status201Created);
            created.Value.Should().BeOfType<AccessLinkDto>().Which.Kind.Should().Be(AccessLinkKind.Invitation);
        }

        [Fact]
        public async Task CreateLink_ForAnActiveUser_GivesAResetLink()
        {
            await SignInAsAdminAsync();

            var link = (await _controller.CreateLink(_admin.Id.ToString())).Value!;

            link.Kind.Should().Be(AccessLinkKind.Reset);
        }

        [Fact]
        public async Task ChangeRoleAccessAndRevoke_AnswerNoContent()
        {
            await SignInAsAdminAsync();
            var (bob, _) = await _access.InviteAsync("bob@example.com", UserRole.User, "Ada");
            var id = bob.Id.ToString();

            (await _controller.ChangeRole(id, new RoleChangeRequest(UserRole.Admin))).Should().BeOfType<NoContentResult>();
            (await _controller.ChangeAccess(id, new AccessChangeRequest(false))).Should().BeOfType<NoContentResult>();
            (await _controller.ChangeAccess(id, new AccessChangeRequest(true))).Should().BeOfType<NoContentResult>();
            (await _controller.RevokeInvitation(id)).Should().BeOfType<NoContentResult>();

            (await _controller.Get()).Value!.Should().ContainSingle();
        }

        [Fact]
        public async Task ChangeRole_OfTheSignedInAdmin_IsRefused()
        {
            await SignInAsAdminAsync();

            var act = () => _controller.ChangeRole(_admin.Id.ToString(), new RoleChangeRequest(UserRole.User));

            (await act.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
        }

        private async Task SignInAsAdminAsync()
        {
            await _access.EnsureInitialAdminAsync("ada@example.com", Password);
            _admin = (await _access.SignInAsync("ada@example.com", Password))!;
            _controller.ControllerContext = new ControllerContext
            {
                HttpContext = new DefaultHttpContext { User = AccessClaims.CreatePrincipal(_admin) }
            };
        }
    }
}
