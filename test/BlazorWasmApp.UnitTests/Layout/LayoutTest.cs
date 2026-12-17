using System.Net;
using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Layout;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Layout
{
    [Trait("Category", "UnitTests")]
    public class LayoutTest : ComponentTestBase
    {
        [Fact]
        public void NavMenu_ForAnAdmin_ShowsTheUsersPage()
        {
            Authorization.SetAuthorized("Ada Admin");
            Authorization.SetRoles("Admin");

            var menu = Render<NavMenu>();

            menu.FindAll("a").Select(x => x.TextContent).Should().Contain("Users");
            menu.Find(".me .name").TextContent.Should().Be("Ada Admin");
            menu.Find(".me .role").TextContent.Should().Be("Admin");
        }

        [Fact]
        public void NavMenu_ForAUser_HidesTheUsersPage()
        {
            Authorization.SetAuthorized("Uma User");

            var menu = Render<NavMenu>();

            menu.FindAll("a").Select(x => x.TextContent).Should().NotContain("Users");
            menu.Find(".me .role").TextContent.Should().Be("User");
        }

        [Fact]
        public void SignOut_EndsTheSessionAndOpensTheSignIn()
        {
            Authorization.SetAuthorized("Uma User");
            Api.Answer("POST /access/signout", HttpStatusCode.NoContent);
            var menu = Render<NavMenu>();

            menu.Find("button[aria-label='Sign out']").Click();

            menu.WaitForAssertion(() => CurrentPath.Should().Be("/signin"));
            Api.WasCalled("POST /access/signout").Should().BeTrue();
            Toasts.Text.Should().Be("Signed out");
        }

        [Fact]
        public void MainLayout_ListensToTheShortcuts_AndShowsThePage()
        {
            Authorization.SetAuthorized("Uma User");

            var layout = Render<MainLayout>(p => p.Add(x => x.Body, "<p id=\"page\">page</p>"));

            layout.Find("#page").TextContent.Should().Be("page");
            JSInterop.VerifyInvoke("salesPortal.listenToShortcuts");
        }

        [Fact]
        public void AuthLayout_ShowsThePage()
        {
            var layout = Render<AuthLayout>(p => p.Add(x => x.Body, "<p id=\"page\">page</p>"));

            layout.Find("#page").TextContent.Should().Be("page");
        }
    }
}
