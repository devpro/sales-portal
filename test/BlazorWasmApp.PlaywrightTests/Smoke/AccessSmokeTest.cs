using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Hosting;
using Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Pages;
using Microsoft.Playwright;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.PlaywrightTests.Smoke
{
    /// <summary>
    /// Drive the access of a user through the UI and the CRM Adapter: invitation, sign-in, reset.
    /// </summary>
    [Trait("Category", "E2eTests")]
    public class AccessSmokeTest(End2EndFixture fixture) : SmokeTestBase(fixture)
    {
        [Fact]
        public async Task ProtectedPage_WithoutASession_OpensTheSignIn()
        {
            await Page.GotoAsync("/customers");

            await new SignInPage(Page).WaitForReadyAsync();
            Assert.Contains("returnUrl=customers", Page.Url);
        }

        [Fact]
        public async Task SignIn_WithAWrongPassword_ShowsAnError()
        {
            var signIn = await new SignInPage(Page).OpenAsync();

            await signIn.SubmitAsync(Fixture.AdminEmail, "not the password");

            await Assertions.Expect(signIn.Error).ToContainTextAsync("not correct");
        }

        [Fact]
        public async Task Invitation_ThenReset_GiveAccessWithTheNewPassword()
        {
            var email = $"user-{Guid.NewGuid():N}@{End2EndFixture.EmailDomain}";
            // registers the cleanup before the creation, so that a failure at any step leaves no user behind
            TrackCleanup(() => End2EndFixture.DeleteUserAsync(email));

            var admin = await SignInAsAdminAsync();
            var users = await admin.OpenUsersAsync();
            var invitation = await users.InviteAsync(email);
            await users.SignOutAsync();

            var invitationPage = await LinkPage.Invitation(Page).OpenAsync(invitation);
            var home = await invitationPage.AcceptAsync("Jordan Lee", "first password of jordan");
            await Assertions.Expect(home.UsersLink).ToBeHiddenAsync();
            var signIn = await home.SignOutAsync();

            home = await signIn.SignInAsync(Fixture.AdminEmail, Fixture.AdminPassword);
            users = await home.OpenUsersAsync();
            var reset = await users.CreateResetLinkAsync(email);
            await users.SignOutAsync();

            var resetPage = await LinkPage.Reset(Page).OpenAsync(reset);
            signIn = await resetPage.SetPasswordAsync("second password of jordan");
            await signIn.SignInAsync(email, "second password of jordan");

            var expired = await LinkPage.Reset(Page).OpenAsync(reset);
            await Assertions.Expect(expired.Expired).ToBeVisibleAsync();
        }
    }
}
