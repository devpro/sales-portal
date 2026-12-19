using AwesomeAssertions;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using Xunit;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access
{
    [Trait("Category", "UnitTests")]
    public class AccessTokensTest
    {
        [Fact]
        public void Create_ReturnsAUrlSafeTokenThatIsNewEachTime()
        {
            var first = AccessTokens.Create();
            var second = AccessTokens.Create();

            first.Should().MatchRegex("^[A-Za-z0-9_-]{43}$");
            second.Should().NotBe(first);
        }

        [Fact]
        public void Hash_IsTheSameForTheSameToken_AndHidesIt()
        {
            var token = AccessTokens.Create();

            AccessTokens.Hash(token).Should().Be(AccessTokens.Hash(token)).And.MatchRegex("^[0-9a-f]{64}$").And.NotContain(token);
        }

        [Theory]
        [InlineData(null, false)]
        [InlineData("eleven char", false)]
        [InlineData("twelve chars", true)]
        public void PasswordPolicy_RequiresTwelveCharacters(string? password, bool expected)
        {
            PasswordPolicy.IsValid(password).Should().Be(expected);
        }
    }
}
