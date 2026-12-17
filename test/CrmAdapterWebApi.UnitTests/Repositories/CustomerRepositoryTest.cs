using System.Net;
using System.Net.Http.Json;
using AwesomeAssertions;
using Devpro.Common.AspNetCore.Mvc;
using Devpro.SalesPortal.CrmAdapterWebApi.Repositories;
using Devpro.SalesPortal.SalesDomain.Dtos;
using Microsoft.Extensions.Logging.Abstractions;
using Xunit;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Repositories
{
    [Trait("Category", "UnitTests")]
    public class CustomerRepositoryTest
    {
        private static readonly CustomerDto s_customer = new() { Id = "42", Name = "Acme" };

        [Fact]
        public async Task EveryCall_SendsTheRequestAndReadsTheResponse()
        {
            (await Run(s_customer, x => x.FindOneAsync("42"), "GET /customers/42")).Should().BeEquivalentTo(s_customer);
            (await Run(new[] { s_customer }, x => x.FindAllAsync(), "GET /customers")).Should().ContainSingle().Which.Should().BeEquivalentTo(s_customer);
            (await Run(s_customer, x => x.CreateAsync(s_customer), "POST /customers")).Should().BeEquivalentTo(s_customer);
            await Run<object?>(null, async x => { await x.UpdateAsync("42", s_customer); return null; }, "PUT /customers/42");
            await Run<object?>(null, async x => { await x.DeleteAsync("42"); return null; }, "DELETE /customers/42");
        }

        [Fact]
        public async Task EveryCall_WithAFailureResponse_Throws()
        {
            var repository = CreateRepository(new StubHandler(HttpStatusCode.InternalServerError, null));
            Func<Task>[] calls =
            [
                () => repository.FindOneAsync("42"),
                () => repository.FindAllAsync(),
                () => repository.CreateAsync(s_customer),
                () => repository.UpdateAsync("42", s_customer),
                () => repository.DeleteAsync("42")
            ];

            foreach (var call in calls)
            {
                await call.Should().ThrowAsync<Exception>().WithMessage("*not*success*");
            }
        }

        [Fact]
        public async Task FindOneAsync_WithANotFoundResponse_ReturnsNull()
        {
            var repository = CreateRepository(new StubHandler(HttpStatusCode.NotFound, null));

            (await repository.FindOneAsync("42")).Should().BeNull();
        }

        [Fact]
        public async Task EveryCall_WithABadRequestResponse_ThrowsInvalidRequest()
        {
            var repository = CreateRepository(new StubHandler(HttpStatusCode.BadRequest, null));
            Func<Task>[] calls =
            [
                () => repository.FindOneAsync("abc"),
                () => repository.UpdateAsync("abc", s_customer),
                () => repository.DeleteAsync("abc")
            ];

            foreach (var call in calls)
            {
                await call.Should().ThrowAsync<InvalidRequestException>();
            }
        }

        [Fact]
        public async Task CreateAsync_WithoutDataInTheResponse_Throws()
        {
            var repository = CreateRepository(new StubHandler(HttpStatusCode.Created, null));

            var call = () => repository.CreateAsync(s_customer);

            await call.Should().ThrowAsync<Exception>().WithMessage("*no data*");
        }

        private static async Task<T> Run<T>(object? body, Func<CustomerRepository, Task<T>> call, string expectedRequest)
        {
            var handler = new StubHandler(HttpStatusCode.OK, body);
            var result = await call(CreateRepository(handler));
            handler.LastRequest.Should().Be(expectedRequest);
            return result;
        }

        private static CustomerRepository CreateRepository(StubHandler handler)
        {
            return new CustomerRepository(NullLogger<CustomerRepository>.Instance, new HttpClient(handler) { BaseAddress = new Uri("http://crm-data") });
        }

        private sealed class StubHandler(HttpStatusCode statusCode, object? body) : HttpMessageHandler
        {
            public string? LastRequest { get; private set; }

            protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken cancellationToken)
            {
                LastRequest = $"{request.Method} {request.RequestUri?.AbsolutePath}";
                return Task.FromResult(new HttpResponseMessage(statusCode) { Content = JsonContent.Create(body) });
            }
        }
    }
}
