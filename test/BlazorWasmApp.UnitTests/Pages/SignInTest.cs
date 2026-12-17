using System.Net;
using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Pages.Access;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Components;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Pages
{
    [Trait("Category", "UnitTests")]
    public class SignInTest : ComponentTestBase
    {
        [Theory]
        [InlineData(null, "/")]
        [InlineData("customers?open=1", "/customers?open=1")]
        [InlineData("https://elsewhere.test/", "/")]
        [InlineData("//elsewhere.test/", "/")]
        public void SignIn_WithTheRightPassword_OpensTheAskedPageOfTheApp(string? returnUrl, string path)
        {
            Api.Answer("POST /access/signin", new CurrentUserDto("1", "ada@example.com", "Ada Lovelace", UserRole.Admin));
            Services.GetRequiredService<NavigationManager>().NavigateTo(returnUrl is null ? "signin" : $"signin?returnUrl={Uri.EscapeDataString(returnUrl)}");
            var page = Render<SignIn>();

            Submit(page, "ada@example.com", "the right password");

            page.WaitForAssertion(() => CurrentPath.Should().Be(path));
            Toasts.Text.Should().Be("Welcome back, Ada");
            Api.Calls.Should().ContainSingle().Which.Body.Should().Contain("\"password\":\"the right password\"");
        }

        [Fact]
        public void SignIn_WithAWrongPassword_ShowsTheReason()
        {
            Api.Answer("POST /access/signin", HttpStatusCode.Unauthorized);
            var page = Render<SignIn>();

            Submit(page, "ada@example.com", "a wrong password");

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("not correct"));
            CurrentPath.Should().Be("/");
            page.Find("button[type=submit]").TextContent.Should().Be("Sign in");
        }

        [Fact]
        public void SignIn_WithAnUnreachableService_ShowsTheError()
        {
            Api.IsUnreachable = true;
            var page = Render<SignIn>();

            Submit(page, "ada@example.com", "a password");

            page.WaitForAssertion(() => page.Find("[role=alert]").TextContent.Should().Contain("not reachable"));
        }

        private static void Submit(IRenderedComponent<SignIn> page, string email, string password)
        {
            page.Find("#email").Input(email);
            page.Find("#password").Input(password);
            page.Find("form").Submit();
        }
    }
}
