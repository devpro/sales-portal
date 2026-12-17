using AwesomeAssertions;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Logging.Abstractions;
using MongoDB.Bson;
using Xunit;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access
{
    [Trait("Category", "UnitTests")]
    public class AccessServiceTest
    {
        private const string Password = "correct horse battery";

        private readonly InMemoryUserRepository _repository = new();

        private readonly FixedTimeProvider _time = new();

        private readonly AccessService _service;

        public AccessServiceTest()
        {
            _service = new AccessService(_repository, new PasswordHasher<User>(), _time, new AccessOptions(), NullLogger<AccessService>.Instance);
        }

        [Fact]
        public async Task SignInAsync_WithTheRightPassword_ReturnsTheUserAndRecordsTheTime()
        {
            var user = await CreateActiveUserAsync("sam@example.com");

            var signedIn = await _service.SignInAsync(" SAM@example.com ", Password);

            signedIn.Should().NotBeNull();
            signedIn!.Id.Should().Be(user.Id);
            signedIn.LastSignInAt.Should().Be(_time.Now);
        }

        [Fact]
        public async Task SignInAsync_WithAWrongPasswordAnUnknownEmailOrNoAccess_ReturnsNull()
        {
            var user = await CreateActiveUserAsync("sam@example.com");
            (await _service.SignInAsync("sam@example.com", "wrong password!")).Should().BeNull();
            (await _service.SignInAsync("nobody@example.com", Password)).Should().BeNull();

            await _service.SetAccessAsync(ObjectId.GenerateNewId().ToString(), user.Id.ToString(), false);

            (await _service.SignInAsync("sam@example.com", Password)).Should().BeNull();
        }

        [Fact]
        public async Task SignInAsync_AfterFiveFailures_LocksTheAccountForFifteenMinutes()
        {
            await CreateActiveUserAsync("sam@example.com");
            for (var i = 0; i < 5; i++)
            {
                (await _service.SignInAsync("sam@example.com", "wrong password!")).Should().BeNull();
            }

            (await _service.SignInAsync("sam@example.com", Password)).Should().BeNull("the account is locked");
            (await _repository.FindByEmailAsync("sam@example.com"))!.LockedUntil.Should().Be(_time.Now.AddMinutes(15));

            _time.Now = _time.Now.AddMinutes(15).AddSeconds(1);

            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull();
        }

        [Fact]
        public async Task SignInAsync_WithASuccessBeforeTheFifthFailure_StartsTheCountAgain()
        {
            await CreateActiveUserAsync("sam@example.com");
            for (var i = 0; i < 4; i++)
            {
                await _service.SignInAsync("sam@example.com", "wrong password!");
            }

            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull();
            for (var i = 0; i < 4; i++)
            {
                await _service.SignInAsync("sam@example.com", "wrong password!");
            }

            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull("only four failures followed the last success");
        }

        [Fact]
        public async Task ResetPasswordAsync_RemovesTheLock()
        {
            var user = await CreateActiveUserAsync("sam@example.com");
            for (var i = 0; i < 5; i++)
            {
                await _service.SignInAsync("sam@example.com", "wrong password!");
            }

            var link = await _service.CreateLinkAsync(user.Id.ToString());
            await _service.ResetPasswordAsync(link.Token, "a brand new password");

            (await _service.SignInAsync("sam@example.com", "a brand new password")).Should().NotBeNull();
        }

        [Fact]
        public async Task InviteAsync_StoresTheHashOfTheTokenOnly_AndTheUserIsInvited()
        {
            var (user, link) = await _service.InviteAsync("New.Person@Example.com", UserRole.User, "Alex Martin");

            user.Email.Should().Be("new.person@example.com");
            user.Status.Should().Be(UserStatus.Invited);
            user.InvitedBy.Should().Be("Alex Martin");
            link.Kind.Should().Be(AccessLinkKind.Invitation);
            link.ExpiresAt.Should().Be(_time.Now.AddHours(72));
            link.Token.Should().HaveLength(43);
            user.Link!.TokenHash.Should().Be(AccessTokens.Hash(link.Token)).And.NotBe(link.Token);
        }

        [Theory]
        [InlineData("not-an-email")]
        [InlineData("")]
        public async Task InviteAsync_WithAnInvalidEmail_IsRefused(string email)
        {
            var call = () => _service.InviteAsync(email, UserRole.User, "Alex");

            (await call.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Invalid);
        }

        [Fact]
        public async Task InviteAsync_WithAnEmailInUse_IsAConflict()
        {
            await _service.InviteAsync("sam@example.com", UserRole.User, "Alex");

            var call = () => _service.InviteAsync("SAM@example.com", UserRole.Admin, "Alex");

            (await call.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
        }

        [Fact]
        public async Task AcceptInvitationAsync_ActivatesTheAccount_AndTheLinkWorksOnce()
        {
            var (_, link) = await _service.InviteAsync("sam@example.com", UserRole.User, "Alex");
            (await _service.FindByLinkAsync(link.Token)).Should().NotBeNull();

            var user = await _service.AcceptInvitationAsync(link.Token, " Sam Rivera ", Password);

            user.Name.Should().Be("Sam Rivera");
            user.Status.Should().Be(UserStatus.Active);
            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull();
            (await _service.FindByLinkAsync(link.Token)).Should().BeNull();
            var again = () => _service.AcceptInvitationAsync(link.Token, "Sam", Password);
            (await again.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.NotFound);
        }

        [Fact]
        public async Task AcceptInvitationAsync_AfterTheLinkExpired_IsRefused()
        {
            var (_, link) = await _service.InviteAsync("sam@example.com", UserRole.User, "Alex");
            _time.Now = _time.Now.AddHours(72).AddSeconds(1);

            (await _service.FindByLinkAsync(link.Token)).Should().BeNull();
            var call = () => _service.AcceptInvitationAsync(link.Token, "Sam", Password);
            (await call.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.NotFound);
        }

        [Theory]
        [InlineData("Sam", "too short")]
        [InlineData("  ", Password)]
        public async Task AcceptInvitationAsync_WithAShortPasswordOrNoName_IsRefused(string name, string password)
        {
            var (_, link) = await _service.InviteAsync("sam@example.com", UserRole.User, "Alex");

            var call = () => _service.AcceptInvitationAsync(link.Token, name, password);

            (await call.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Invalid);
        }

        [Fact]
        public async Task CreateLinkAsync_ForAnActiveUser_StartsAReset_ThatReplacesThePassword()
        {
            var user = await CreateActiveUserAsync("sam@example.com");
            var stamp = user.SecurityStamp;

            var link = await _service.CreateLinkAsync(user.Id.ToString());

            link.Kind.Should().Be(AccessLinkKind.Reset);
            (await _repository.FindByIdAsync(user.Id.ToString()))!.Status.Should().Be(UserStatus.ResetPending);
            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull("the current password works until the reset is done");

            await _service.ResetPasswordAsync(link.Token, "a brand new password");

            (await _service.SignInAsync("sam@example.com", Password)).Should().BeNull();
            var updated = await _service.SignInAsync("sam@example.com", "a brand new password");
            updated!.Status.Should().Be(UserStatus.Active);
            updated.SecurityStamp.Should().NotBe(stamp, "a reset signs out every session");
            (await _service.FindSessionUserAsync(user.Id.ToString(), stamp)).Should().BeNull();
        }

        [Fact]
        public async Task CreateLinkAsync_ForAnInvitedUser_ReplacesTheInvitationLink()
        {
            var (user, first) = await _service.InviteAsync("sam@example.com", UserRole.User, "Alex");

            var second = await _service.CreateLinkAsync(user.Id.ToString());

            second.Kind.Should().Be(AccessLinkKind.Invitation);
            (await _service.FindByLinkAsync(first.Token)).Should().BeNull();
            (await _service.FindByLinkAsync(second.Token)).Should().NotBeNull();
        }

        [Fact]
        public async Task CreateLinkAsync_ForAUserWithoutAccessOrUnknown_IsRefused()
        {
            var user = await CreateActiveUserAsync("sam@example.com");
            await _service.SetAccessAsync(ObjectId.GenerateNewId().ToString(), user.Id.ToString(), false);

            var disabled = () => _service.CreateLinkAsync(user.Id.ToString());
            var unknown = () => _service.CreateLinkAsync(ObjectId.GenerateNewId().ToString());

            (await disabled.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
            (await unknown.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.NotFound);
        }

        [Fact]
        public async Task SetAccessAsync_ToOff_EndsTheSessionsAndTheLink()
        {
            var user = await CreateActiveUserAsync("sam@example.com");
            var link = await _service.CreateLinkAsync(user.Id.ToString());

            await _service.SetAccessAsync(ObjectId.GenerateNewId().ToString(), user.Id.ToString(), false);

            (await _service.FindSessionUserAsync(user.Id.ToString(), user.SecurityStamp)).Should().BeNull();
            (await _service.FindByLinkAsync(link.Token)).Should().BeNull();

            await _service.SetAccessAsync(ObjectId.GenerateNewId().ToString(), user.Id.ToString(), true);

            (await _service.SignInAsync("sam@example.com", Password)).Should().NotBeNull();
        }

        [Fact]
        public async Task ChangeRoleAndSetAccess_OnTheOwnAccount_AreRefused()
        {
            var admin = await CreateActiveUserAsync("alex@example.com", UserRole.Admin);
            var id = admin.Id.ToString();

            var role = () => _service.ChangeRoleAsync(id, id, UserRole.User);
            var access = () => _service.SetAccessAsync(id, id, false);

            (await role.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
            (await access.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
        }

        [Fact]
        public async Task ChangeRoleAsync_UpdatesTheRole()
        {
            var user = await CreateActiveUserAsync("sam@example.com");

            await _service.ChangeRoleAsync(ObjectId.GenerateNewId().ToString(), user.Id.ToString(), UserRole.Admin);

            (await _repository.FindByIdAsync(user.Id.ToString()))!.Role.Should().Be(UserRole.Admin);
        }

        [Fact]
        public async Task RevokeInvitationAsync_RemovesAnInvitedUserOnly()
        {
            var (invited, _) = await _service.InviteAsync("jordan@example.com", UserRole.User, "Alex");
            var active = await CreateActiveUserAsync("sam@example.com");

            await _service.RevokeInvitationAsync(invited.Id.ToString());
            var call = () => _service.RevokeInvitationAsync(active.Id.ToString());

            (await _repository.FindByIdAsync(invited.Id.ToString())).Should().BeNull();
            (await call.Should().ThrowAsync<AccessException>()).Which.Error.Should().Be(AccessError.Conflict);
        }

        [Fact]
        public async Task FindSessionUserAsync_WithTheCurrentStamp_ReturnsTheUser()
        {
            var user = await CreateActiveUserAsync("sam@example.com");

            (await _service.FindSessionUserAsync(user.Id.ToString(), user.SecurityStamp)).Should().NotBeNull();
            (await _service.FindSessionUserAsync(user.Id.ToString(), "old")).Should().BeNull();
            (await _service.FindSessionUserAsync("not-an-id", user.SecurityStamp)).Should().BeNull();
        }

        [Fact]
        public async Task EnsureInitialAdminAsync_CreatesTheAdminOnlyWhenNoneExists()
        {
            (await _service.EnsureInitialAdminAsync("", "")).Should().BeFalse();
            (await _service.EnsureInitialAdminAsync("admin@example.com", Password)).Should().BeTrue();
            (await _service.EnsureInitialAdminAsync("other@example.com", Password)).Should().BeFalse();

            var admin = await _service.SignInAsync("admin@example.com", Password);
            admin!.Role.Should().Be(UserRole.Admin);
            admin.Name.Should().Be("Admin");
        }

        [Fact]
        public async Task EnsureInitialAdminAsync_WithAShortPassword_Throws()
        {
            var call = () => _service.EnsureInitialAdminAsync("admin@example.com", "short");

            await call.Should().ThrowAsync<InvalidOperationException>().WithMessage("*12 characters*");
        }

        private async Task<User> CreateActiveUserAsync(string email, UserRole role = UserRole.User)
        {
            var (user, link) = await _service.InviteAsync(email, role, "Alex");
            return await _service.AcceptInvitationAsync(link.Token, "Sam Rivera", Password);
        }

        private sealed class FixedTimeProvider : TimeProvider
        {
            public DateTimeOffset Now { get; set; } = new(2026, 12, 17, 9, 0, 0, TimeSpan.Zero);

            public override DateTimeOffset GetUtcNow() => Now;
        }
    }
}
