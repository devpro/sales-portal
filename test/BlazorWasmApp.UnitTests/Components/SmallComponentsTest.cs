using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Components;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Components
{
    [Trait("Category", "UnitTests")]
    public class SmallComponentsTest : ComponentTestBase
    {
        [Theory]
        [InlineData("Ada Lovelace", "AL")]
        [InlineData("acme corp and co", "AC")]
        [InlineData("  ", "?")]
        [InlineData("#1 Corp", "C")]
        public void Avatar_ShowsTheInitialsOfTheFirstTwoWords(string name, string initials)
        {
            var avatar = Render<Avatar>(p => p.Add(x => x.Name, name).Add(x => x.Class, "round"));

            avatar.Find("span").TextContent.Should().Be(initials);
            avatar.Find("span").ClassList.Should().Contain("round");
        }

        [Fact]
        public void Avatar_GivesTheSameColorToTheSameName()
        {
            var first = Render<Avatar>(p => p.Add(x => x.Name, "Acme"));
            var second = Render<Avatar>(p => p.Add(x => x.Name, "Acme"));
            var other = Render<Avatar>(p => p.Add(x => x.Name, "Globex"));

            first.Find("span").GetAttribute("style").Should().Be(second.Find("span").GetAttribute("style"));
            first.Find("span").GetAttribute("style").Should().NotBe(other.Find("span").GetAttribute("style"));
        }

        [Fact]
        public void Icon_WithAKnownName_DrawsItsPaths()
        {
            var icon = Render<Icon>(p => p.Add(x => x.Name, "check").Add(x => x.Style, "width: 10px"));

            icon.Find("svg").InnerHtml.Should().Contain("path");
            icon.Find("svg").GetAttribute("style").Should().Be("width: 10px");
        }

        [Fact]
        public void Icon_WithAnUnknownName_DrawsNothing()
        {
            var icon = Render<Icon>(p => p.Add(x => x.Name, "unknown"));

            icon.Find("svg").InnerHtml.Should().BeEmpty();
        }

        [Fact]
        public void EmptyState_ShowsTheTitleAndTheContent()
        {
            var empty = Render<EmptyState>(p => p.Add(x => x.Title, "Nothing yet").AddChildContent("Create one."));

            empty.Find("strong").TextContent.Should().Be("Nothing yet");
            empty.Markup.Should().Contain("Create one.");
        }

        [Fact]
        public void PasswordInput_ShowsAndHidesThePassword_AndGivesWhatIsTyped()
        {
            string? typed = null;
            var input = Render<PasswordInput>(p => p
                .Add(x => x.Id, "password")
                .Add(x => x.Label, "Password")
                .Add(x => x.ValueChanged, value => typed = value));

            input.Find("input").GetAttribute("type").Should().Be("password");
            input.Find("button").Click();
            input.Find("input").GetAttribute("type").Should().Be("text");
            input.Find("button").GetAttribute("aria-label").Should().Be("Hide the password");

            input.Find("input").Input("a secret");

            typed.Should().Be("a secret");
        }

        [Fact]
        public void RoleSwitch_GivesTheRoleThatIsPicked_AndIgnoresTheCurrentOne()
        {
            var picked = new List<UserRole>();
            var roles = Render<RoleSwitch>(p => p
                .Add(x => x.Role, UserRole.User)
                .Add(x => x.LabelledBy, "role")
                .Add(x => x.RoleChanged, role => picked.Add(role)));

            roles.FindAll("button")[0].GetAttribute("aria-pressed").Should().Be("true");
            roles.FindAll("button")[0].Click();
            roles.FindAll("button")[1].Click();

            picked.Should().Equal(UserRole.Admin);
        }

        [Fact]
        public void RedirectToSignIn_KeepsThePageToComeBackTo()
        {
            Services.GetRequiredService<Microsoft.AspNetCore.Components.NavigationManager>().NavigateTo("customers?open=1");

            Render<RedirectToSignIn>();

            CurrentPath.Should().Be("/signin?returnUrl=customers%3Fopen%3D1");
        }

        [Fact]
        public void RedirectToSignIn_FromTheHome_HasNoReturnAddress()
        {
            Render<RedirectToSignIn>();

            CurrentPath.Should().Be("/signin");
        }
    }
}
