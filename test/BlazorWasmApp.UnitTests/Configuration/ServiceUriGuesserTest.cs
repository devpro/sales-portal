using AwesomeAssertions;
using Devpro.SalesPortal.BlazorWasmApp.Configuration;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Configuration
{
    [Trait("Category", "UnitTests")]
    public class ServiceUriGuesserTest
    {
        [Theory]
        [InlineData("http://localhost:5268/", "http://localhost:5261/")]
        [InlineData("https://localhost:7212/", "https://localhost:7021/")]
        [InlineData("http://localhost:9001/", "http://localhost:9002/")]
        [InlineData("https://sales-portal.my.domain/", "https://crm-adapter.my.domain/")]
        [InlineData("https://other.my.domain:9001/", "https://other.my.domain:9001/")]
        public void FindBackendUri_ReturnsTheCrmAdapter(string hostAddress, string expected)
        {
            ServiceUriGuesser.FindBackendUri(hostAddress).Should().Be(new Uri(expected));
        }

        [Theory]
        [InlineData("https://crm.my.domain/", "https://crm.my.domain/")]
        [InlineData("", "https://crm-adapter.my.domain/")]
        public void FindBackendUri_UsesTheConfiguredUrlFirst(string configuredUrl, string expected)
        {
            ServiceUriGuesser.FindBackendUri("https://sales-portal.my.domain/", configuredUrl).Should().Be(new Uri(expected));
        }
    }
}
