using System.Net;
using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Pages.Access;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Access;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Pages
{
    [Trait("Category", "UnitTests")]
    public class LinkPagesTest : ComponentTestBase
    {
        private const string Token = "the-token";

        [Fact]
        public void Invite_WithAValidLink_CreatesTheAccountAndSignsIn()
        {
            AnswerLink(AccessLinkKind.Invitation);
            Api.Answer("POST /access/invitations/accept", new CurrentUserDto("2", "jo@example.com", "Jo Lee", UserRole.User));
            var page = Render<Invite>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("Join Sales Portal"));
            page.Find(".sub").TextContent.Should().Be("Ada Admin sent an invitation.");

            page.Find("#name").Input("Jo Lee");
            TypePasswords(page, "a long enough password", "a long enough password");
            page.Find("form").Submit();

            page.WaitForAssertion(() => Access.CurrentUser!.Name.Should().Be("Jo Lee"));
            Toasts.Text.Should().Be("Welcome, Jo");
            Api.Calls.Last().Body.Should().Contain("\"token\":\"the-token\"").And.Contain("\"name\":\"Jo Lee\"");
        }

        [Fact]
        public void Invite_ChecksThePasswordAsItIsTyped()
        {
            AnswerLink(AccessLinkKind.Invitation);
            var page = Render<Invite>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => page.Find("#name").Input("Jo Lee"));

            TypePasswords(page, "too short", "too short");
            page.Find("button[type=submit]").HasAttribute("disabled").Should().BeTrue();
            page.FindAll(".checks .ok").Should().BeEmpty();

            TypePasswords(page, "a long enough password", "another password");
            page.FindAll(".checks li")[0].ClassList.Should().Contain("ok");
            page.FindAll(".checks li")[1].ClassList.Should().NotContain("ok");
            page.Find("button[type=submit]").HasAttribute("disabled").Should().BeTrue();

            TypePasswords(page, "a long enough password", "a long enough password");
            page.Find("button[type=submit]").HasAttribute("disabled").Should().BeFalse();
        }

        [Theory]
        [InlineData(HttpStatusCode.NotFound)]
        [InlineData(HttpStatusCode.Gone)]
        public void Invite_WithALinkThatNoLongerWorks_SaysSo(HttpStatusCode status)
        {
            Api.Answer($"GET /access/links/{Token}", status);

            var page = Render<Invite>(p => p.Add(x => x.Token, Token));

            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("This link no longer works"));
        }

        [Fact]
        public void Invite_WithTheLinkOfAReset_SaysTheLinkNoLongerWorks()
        {
            AnswerLink(AccessLinkKind.Reset);

            var page = Render<Invite>(p => p.Add(x => x.Token, Token));

            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("This link no longer works"));
        }

        [Fact]
        public void Invite_WithTooManyAttempts_SaysToWait()
        {
            Api.Answer($"GET /access/links/{Token}", HttpStatusCode.TooManyRequests);

            var page = Render<Invite>(p => p.Add(x => x.Token, Token));

            page.WaitForAssertion(() => page.Markup.Should().Contain("This link no longer works"));
        }

        [Fact]
        public void Invite_WithAnUnreachableService_SaysTheLinkNoLongerWorks()
        {
            Api.IsUnreachable = true;

            var page = Render<Invite>(p => p.Add(x => x.Token, Token));

            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("This link no longer works"));
        }

        [Fact]
        public void Invite_WithARefusal_ShowsTheStatus()
        {
            AnswerLink(AccessLinkKind.Invitation);
            Api.Answer("POST /access/invitations/accept", HttpStatusCode.BadRequest);
            var page = Render<Invite>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => page.Find("#name").Input("Jo Lee"));
            TypePasswords(page, "a long enough password", "a long enough password");

            page.Find("form").Submit();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("answered 400"));
            Access.CurrentUser.Should().BeNull();
        }

        [Fact]
        public void Reset_WithAValidLink_SavesThePasswordAndOpensTheSignIn()
        {
            AnswerLink(AccessLinkKind.Reset);
            Api.Answer("POST /access/resets/complete", HttpStatusCode.NoContent);
            var page = Render<Reset>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("Set a new password"));

            TypePasswords(page, "a long enough password", "a long enough password");
            page.Find("form").Submit();

            page.WaitForAssertion(() => CurrentPath.Should().Be("/signin"));
            Toasts.Text.Should().StartWith("Password saved");
        }

        [Fact]
        public void Reset_WhenTheLinkWasUsedMeanwhile_SaysTheLinkNoLongerWorks()
        {
            AnswerLink(AccessLinkKind.Reset);
            Api.Answer("POST /access/resets/complete", HttpStatusCode.NotFound);
            var page = Render<Reset>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => TypePasswords(page, "a long enough password", "a long enough password"));

            page.Find("form").Submit();

            page.WaitForAssertion(() => page.Find("h1").TextContent.Should().Be("This link no longer works"));
        }

        [Fact]
        public void Reset_WithAnUnreachableServiceOnSave_ShowsTheError()
        {
            AnswerLink(AccessLinkKind.Reset);
            var page = Render<Reset>(p => p.Add(x => x.Token, Token));
            page.WaitForAssertion(() => TypePasswords(page, "a long enough password", "a long enough password"));
            Api.IsUnreachable = true;

            page.Find("form").Submit();

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("not reachable"));
        }

        private void AnswerLink(AccessLinkKind kind) =>
            Api.Answer($"GET /access/links/{Token}", new AccessLinkInfoDto(kind, "jo@example.com", UserRole.User, "Ada Admin"));

        private static void TypePasswords<T>(IRenderedComponent<T> page, string password, string confirmation)
            where T : Microsoft.AspNetCore.Components.IComponent
        {
            page.Find("#password").Input(password);
            page.Find("#confirmation").Input(confirmation);
        }
    }
}
