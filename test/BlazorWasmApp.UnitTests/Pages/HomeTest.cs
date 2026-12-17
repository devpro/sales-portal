using AwesomeAssertions;
using Bunit;
using Devpro.SalesPortal.BlazorWasmApp.Pages;
using Devpro.SalesPortal.BlazorWasmApp.UnitTests.Testing;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Pages
{
    [Trait("Category", "UnitTests")]
    public class HomeTest : ComponentTestBase
    {
        [Fact]
        public void Home_ShowsTheCounts_AndTheLatestItemsFirst()
        {
            Api.Answer("GET /customers", Enumerable.Range(1, 7).Select(i => new CustomerDto { Id = $"id-customer-{i}", Name = $"Customer {i}" }).ToArray());
            Api.Answer("GET /opportunities", new[] { new OpportunityDto { Id = "1", Name = "Deal" } });

            var home = Render<Home>();

            home.WaitForAssertion(() => home.FindAll(".stat .value").Select(x => x.TextContent).Should().Equal("1", "7"));
            var latest = home.FindAll(".recent")[1].QuerySelectorAll("li");
            latest.Should().HaveCount(5);
            latest[0].TextContent.Should().Contain("Customer 7").And.Contain("omer-7");
            latest[0].QuerySelector("a")!.GetAttribute("href").Should().Be("customers?open=id-customer-7");
            home.Find("h1").TextContent.Should().StartWith("Good ");
        }

        [Fact]
        public void Home_WithAnUnreachableService_ShowsTheError()
        {
            Api.IsUnreachable = true;

            var home = Render<Home>();

            home.WaitForAssertion(() => home.Find("[role=alert]").TextContent.Should().Contain("could not be loaded"));
            home.FindAll(".stat .value").Select(x => x.TextContent).Should().Equal("-", "-");
        }
    }
}
