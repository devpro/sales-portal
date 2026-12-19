using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Devpro.Common.DataModel;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Devpro.SalesPortal.CrmDataWebApi.IntegrationTests.Resources
{
    public abstract class CrudResourceTestBase<T>(WebApplicationFactory<Program> factory) : IntegrationTestBase(factory)
        where T : class, IDto, new()
    {
        private const string UnknownId = "000000000000000000000001";

        protected abstract string Url { get; }

        private static CancellationToken CancellationToken => TestContext.Current.CancellationToken;

        [Fact]
        public async Task Get_ReturnsSuccessAndCorrectContentType()
        {
            // Arrange
            var client = CreateClient();

            // Act
            var response = await client.GetAsync(Url, CancellationToken);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.OK);
            response.Content.Headers.ContentType?.ToString().Should().Be("application/json; charset=utf-8");
        }

        [Theory]
        [InlineData(null)]
        [InlineData("wrong-key")]
        public async Task Get_WithoutTheRightApiKey_IsUnauthorized(string? apiKey)
        {
            var client = CreateClientWithoutApiKey();
            if (apiKey is not null)
            {
                client.DefaultRequestHeaders.Add("X-Api-Key", apiKey);
            }

            var response = await client.GetAsync(Url, CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        }

        [Fact]
        public async Task Health_WithoutTheApiKey_IsAvailable()
        {
            var response = await CreateClientWithoutApiKey().GetAsync("/health", CancellationToken);

            response.StatusCode.Should().Be(HttpStatusCode.OK);
        }

        [Fact]
        public async Task CreateReadUpdateDelete_KeepsEveryField()
        {
            // Arrange
            var client = CreateClient();
            var name = $"Test {Guid.NewGuid()}";

            // Act & Assert
            var creation = await client.PostAsJsonAsync(Url, new T { Name = name }, CancellationToken);
            creation.StatusCode.Should().Be(HttpStatusCode.Created);
            var created = await creation.Content.ReadFromJsonAsync<T>(CancellationToken);
            created!.Id.Should().MatchRegex("^[0-9a-f]{24}$").And.NotBe(new string('0', 24));
            created.Name.Should().Be(name);

            var itemUrl = $"{Url}/{created.Id}";
            try
            {
                var found = await client.GetFromJsonAsync<T>(itemUrl, CancellationToken);
                found.Should().BeEquivalentTo(created);

                var items = await client.GetFromJsonAsync<List<T>>(Url, CancellationToken);
                items.Should().ContainEquivalentOf(created);

                var update = await client.PutAsJsonAsync(itemUrl, new T { Name = $"{name} updated" }, CancellationToken);
                update.StatusCode.Should().Be(HttpStatusCode.NoContent);
                var updated = await client.GetFromJsonAsync<T>(itemUrl, CancellationToken);
                updated.Should().BeEquivalentTo(new T { Id = created.Id, Name = $"{name} updated" });
            }
            finally
            {
                // ignores the cancellation of the test, so that a timeout leaves no document behind
                var deletion = await client.DeleteAsync(itemUrl, CancellationToken.None);
                deletion.StatusCode.Should().Be(HttpStatusCode.NoContent);
            }

            var missing = await client.GetAsync(itemUrl, CancellationToken);
            missing.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }

        [Fact]
        public async Task Create_WithInvalidId_GeneratesAnId()
        {
            // Arrange
            var client = CreateClient();

            // Act
            var creation = await client.PostAsJsonAsync(Url, new T { Id = "not-an-object-id", Name = $"Test {Guid.NewGuid()}" }, CancellationToken);
            var created = await creation.Content.ReadFromJsonAsync<T>(CancellationToken);
            await client.DeleteAsync($"{Url}/{created!.Id}", CancellationToken.None);

            // Assert
            creation.StatusCode.Should().Be(HttpStatusCode.Created);
            created.Id.Should().MatchRegex("^[0-9a-f]{24}$").And.NotBe(new string('0', 24));
        }

        [Theory]
        [InlineData("GET")]
        [InlineData("PUT")]
        [InlineData("DELETE")]
        public async Task EveryCall_WithAMalformedId_ReturnsBadRequest(string method)
        {
            // Arrange
            var client = CreateClient();
            using var request = new HttpRequestMessage(new HttpMethod(method), $"{Url}/not-an-object-id");
            if (method == "PUT")
            {
                request.Content = JsonContent.Create(new T { Name = "Test" });
            }

            // Act
            var response = await client.SendAsync(request, CancellationToken);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        }

        [Fact]
        public async Task GetById_WithUnknownId_ReturnsNotFound()
        {
            // Arrange
            var client = CreateClient();

            // Act
            var response = await client.GetAsync($"{Url}/{UnknownId}", CancellationToken);

            // Assert
            response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        }
    }
}
