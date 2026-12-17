using AwesomeAssertions;
using Devpro.SalesPortal.BlazorWasmApp.Components;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Xunit;

namespace Devpro.SalesPortal.BlazorWasmApp.UnitTests.Components
{
    [Trait("Category", "UnitTests")]
    public class ItemFilterTest
    {
        private static readonly CustomerDto[] s_items =
        [
            new() { Id = "1", Name = "globex" },
            new() { Id = "2", Name = "Acme" },
            new() { Id = "3", Name = "Initech" }
        ];

        [Theory]
        [InlineData(null)]
        [InlineData("")]
        [InlineData("  ")]
        public void Apply_WithoutSearch_ReturnsEveryItemSortedByName(string? search)
        {
            ItemFilter.Apply(s_items, search).Select(x => x.Name).Should().Equal("Acme", "globex", "Initech");
        }

        [Fact]
        public void Apply_WithSearch_KeepsTheNamesThatContainIt()
        {
            ItemFilter.Apply(s_items, " E ").Select(x => x.Name).Should().Equal("Acme", "globex", "Initech");
            ItemFilter.Apply(s_items, "GLO").Select(x => x.Name).Should().Equal("globex");
            ItemFilter.Apply(s_items, "none").Should().BeEmpty();
        }
    }
}
