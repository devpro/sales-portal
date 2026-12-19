using System.Net;
using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Pages;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Access;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Pages
{
    [Trait("Category", "UnitTests")]
    public class UsersTest : ComponentTestBase
    {
        private static readonly DateTimeOffset s_later = DateTimeOffset.UtcNow.AddDays(3);

        private static readonly UserDto s_admin = new("1", "ada@example.com", "Ada Admin", UserRole.Admin, UserStatus.Active, DateTimeOffset.UtcNow, null, null);

        private static readonly UserDto s_user = new("2", "uma@example.com", "Uma User", UserRole.User, UserStatus.Active, null, null, null);

        private static readonly UserDto s_invited = new("3", "ivy@example.com", "", UserRole.User, UserStatus.Invited, null, s_later, null);

        private static readonly UserDto s_disabled = new("4", "dan@example.com", "Dan Gone", UserRole.User, UserStatus.Disabled, null, null, null);

        private static readonly UserDto s_locked = s_user with { Status = UserStatus.ResetPending, LockedUntil = s_later };

        public UsersTest()
        {
            Access.SetUser(new CurrentUserDto("1", "ada@example.com", "Ada Admin", UserRole.Admin));
        }

        [Fact]
        public void List_ShowsEveryUser_WithTheStatusAndThePendingInvitations()
        {
            Api.Answer("GET /users", new[] { s_admin, s_invited, s_disabled, s_locked });

            var page = Render<Users>();

            page.WaitForAssertion(() => page.Find(".sub").TextContent.Should().Be("4 users, 1 invitation pending"));
            page.FindAll(".row-btn").Select(x => x.GetAttribute("aria-label")).Should().Equal("ada@example.com", "ivy@example.com", "dan@example.com", "uma@example.com");
            page.FindAll("tbody .status").Select(x => x.TextContent).Should().Equal("Active", "Invited", "No access", "Reset pending");
            page.FindAll("tbody tr")[1].TextContent.Should().Contain("Invitation pending");
            page.FindAll("tbody tr")[3].TextContent.Should().Contain("Locked until");
            page.FindAll("tbody tr")[1].TextContent.Should().Contain("Never");
        }

        [Theory]
        [InlineData(1, 0, "1 user")]
        [InlineData(3, 2, "3 users, 2 invitations pending")]
        public void Subtitle_CountsTheUsersAndTheInvitations(int count, int invited, string subtitle)
        {
            Api.Answer("GET /users", Enumerable.Range(0, count).Select(i => (i < invited ? s_invited : s_user) with { Id = $"{i}" }).ToArray());

            var page = Render<Users>();

            page.WaitForAssertion(() => page.Find(".sub").TextContent.Should().Be(subtitle));
        }

        [Fact]
        public void Search_KeepsTheMatchingNamesAndEmails()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            var page = Render<Users>();
            page.WaitForAssertion(() => page.FindAll(".row-btn").Should().HaveCount(2));

            page.Find("#search").Input("UMA@");
            page.FindAll(".row-btn").Should().ContainSingle().Which.GetAttribute("aria-label").Should().Be("uma@example.com");

            page.Find("#search").Input("nobody");
            page.Find("section .empty").TextContent.Should().Contain("Nothing is named like \"nobody\"");
        }

        [Fact]
        public void List_WithAnUnreachableService_ShowsTheError()
        {
            Api.IsUnreachable = true;

            var page = Render<Users>();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("could not be loaded"));
        }

        [Fact]
        public void Invite_CreatesTheInvitation_AndShowsTheLinkToCopy()
        {
            Api.Answer("GET /users", new[] { s_admin });
            Api.Answer("POST /users", new AccessLinkDto("3", AccessLinkKind.Invitation, "the-token", s_later));
            var page = Render<Users>();
            page.WaitForAssertion(() => page.Find(".head .btn-primary").Click());
            page.Find("button[type=submit]").HasAttribute("disabled").Should().BeTrue();

            page.Find("#invite-email").Input("ivy@example.com");
            page.FindAll(".seg button")[1].Click();
            page.Find(".note").TextContent.Should().StartWith("An admin");
            Api.Answer("GET /users", new[] { s_admin, s_invited });
            page.Find("form").Submit();

            page.WaitForAssertion(() => page.Find("#link").GetAttribute("value").Should().EndWith("/invite/the-token"));
            page.Find(".linkbox .title").TextContent.Should().Be("Invitation link");
            Toasts.Text.Should().StartWith("Invitation created");
            Api.Calls.Should().Contain(x => x.Call == "POST /users" && x.Body!.Contains("\"role\":\"Admin\""));
        }

        [Theory]
        [InlineData(true, "Link copied")]
        [InlineData(false, "Select the link and copy it")]
        public void Copy_PutsTheLinkInTheClipboard_OrSaysHowToDoIt(bool copied, string message)
        {
            JSInterop.Setup<bool>("salesPortal.copy", _ => true).SetResult(copied);
            Api.Answer("GET /users", new[] { s_admin, s_invited });
            Api.Answer("POST /users/3/links", new AccessLinkDto("3", AccessLinkKind.Invitation, "the-token", s_later));
            var page = Render<Users>();
            Select(page, "ivy@example.com");
            page.Find(".note").TextContent.Should().Contain("A link is active until");
            page.FindAll(".stack button")[0].Click();
            page.WaitForAssertion(() => Toasts.Text.Should().StartWith("New link created"));

            page.Find(".linkbox .btn-ghost").Click();

            page.WaitForAssertion(() => Toasts.Text.Should().Be(message));
        }

        [Fact]
        public void ResetLink_IsCreatedForAnActiveUser()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            Api.Answer("POST /users/2/links", new AccessLinkDto("2", AccessLinkKind.Reset, "reset-token", s_later));
            var page = Render<Users>();
            Select(page, "uma@example.com");

            page.FindAll(".stack button")[0].Click();

            page.WaitForAssertion(() => page.Find("#link").GetAttribute("value").Should().EndWith("/reset/reset-token"));
            page.Find(".linkbox .title").TextContent.Should().Be("Password reset link");
            Toasts.Text.Should().StartWith("Reset link created");
        }

        [Fact]
        public void Role_IsChangedForAnotherUser()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            Api.Answer("PUT /users/2/role", HttpStatusCode.NoContent);
            var page = Render<Users>();
            Select(page, "uma@example.com");

            page.FindAll(".seg button")[1].Click();

            page.WaitForAssertion(() => Toasts.Text.Should().Be("Uma User is now an admin"));
            Api.Calls.Should().Contain(x => x.Call == "PUT /users/2/role" && x.Body!.Contains("Admin"));
        }

        [Fact]
        public void Role_OfTheSignedInAdmin_CannotBeChanged()
        {
            Api.Answer("GET /users", new[] { s_admin });
            var page = Render<Users>();

            Select(page, "ada@example.com");

            page.FindAll(".seg button").Should().OnlyContain(x => x.HasAttribute("disabled"));
            page.Markup.Should().Contain("Another admin has to change this role");
            page.FindAll(".btn-danger").Should().BeEmpty();
        }

        [Fact]
        public void RemoveAccess_SignsTheUserOut_AndUndoRestoresIt()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            Api.Answer("PUT /users/2/access", HttpStatusCode.NoContent);
            var page = Render<Users>();
            Select(page, "uma@example.com");

            page.Find(".stack .btn-danger").Click();
            page.WaitForAssertion(() => Toasts.Text.Should().Be("Uma User is signed out and has no access"));
            page.InvokeAsync(Toasts.Undo!);

            page.WaitForAssertion(() => Toasts.Text.Should().Be("Uma User has access again"));
            Api.Calls.Where(x => x.Call == "PUT /users/2/access").Select(x => x.Body).Should().Equal("{\"isEnabled\":false}", "{\"isEnabled\":true}");
        }

        [Fact]
        public void RestoreAccess_IsOfferedForAUserWithoutAccess()
        {
            Api.Answer("GET /users", new[] { s_admin, s_disabled });
            Api.Answer("PUT /users/4/access", HttpStatusCode.NoContent);
            var page = Render<Users>();
            Select(page, "dan@example.com");

            page.Find(".stack button").Click();

            page.WaitForAssertion(() => Toasts.Text.Should().Be("Dan Gone has access again"));
        }

        [Fact]
        public void Revoke_DeletesTheInvitation()
        {
            Api.Answer("GET /users", new[] { s_admin, s_invited });
            Api.Answer("DELETE /users/3", HttpStatusCode.NoContent);
            var page = Render<Users>();
            Select(page, "ivy@example.com");

            page.Find(".stack .btn-danger").Click();

            page.WaitForAssertion(() => Toasts.Text.Should().Be("Invitation for ivy@example.com revoked"));
            page.Find(".panel").TextContent.Should().Contain("No user selected");
        }

        [Fact]
        public void LockedUser_ShowsTheEndOfTheLock()
        {
            Api.Answer("GET /users", new[] { s_admin, s_locked });
            var page = Render<Users>();

            Select(page, "uma@example.com");

            page.Find(".panel").TextContent.Should().Contain("Locked after repeated sign-in failures");
        }

        [Fact]
        public void Refusal_ShowsTheReasonOfTheService()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            Api.Answer("PUT /users/2/role", new Dictionary<string, string> { ["title"] = "At least one admin must remain." }, HttpStatusCode.Conflict);
            var page = Render<Users>();
            Select(page, "uma@example.com");

            page.FindAll(".seg button")[1].Click();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Be("At least one admin must remain."));
        }

        [Fact]
        public void Refusal_WithoutReason_ShowsTheStatus()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            Api.Answer("PUT /users/2/role", _ => new HttpResponseMessage(HttpStatusCode.BadGateway) { Content = new StringContent("not json") });
            var page = Render<Users>();
            Select(page, "uma@example.com");

            page.FindAll(".seg button")[1].Click();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("answered 502"));
        }

        [Fact]
        public void Change_WithAnUnreachableService_ShowsTheError()
        {
            Api.Answer("GET /users", new[] { s_admin, s_user });
            var page = Render<Users>();
            Select(page, "uma@example.com");
            Api.IsUnreachable = true;

            page.FindAll(".seg button")[1].Click();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Be("The service is not reachable."));
        }

        [Fact]
        public async Task Shortcuts_OpenTheInvitationAndCloseThePanel()
        {
            Api.Answer("GET /users", new[] { s_admin });
            var page = Render<Users>();
            page.WaitForAssertion(() => page.FindAll(".row-btn").Should().ContainSingle());

            await page.InvokeAsync(() => Shortcuts.OnShortcut("n"));
            page.Find(".panel h2").TextContent.Should().Be("Invite a user");

            await page.InvokeAsync(() => Shortcuts.OnShortcut("escape"));
            page.Find(".panel").TextContent.Should().Contain("No user selected");

            page.Find(".head .btn-primary").Click();
            page.Find(".panel .btn-ghost").Click();
            page.Find(".panel").TextContent.Should().Contain("No user selected");
        }

        private static void Select(IRenderedComponent<Users> page, string email) =>
            page.WaitForAssertion(() => page.Find($".row-btn[aria-label='{email}']").Click());
    }
}
