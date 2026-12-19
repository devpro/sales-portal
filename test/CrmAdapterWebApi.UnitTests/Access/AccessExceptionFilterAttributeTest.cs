using AwesomeAssertions;
using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Abstractions;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.AspNetCore.Routing;
using Xunit;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access
{
    [Trait("Category", "UnitTests")]
    public class AccessExceptionFilterAttributeTest
    {
        [Theory]
        [InlineData(AccessError.NotFound, StatusCodes.Status404NotFound)]
        [InlineData(AccessError.Conflict, StatusCodes.Status409Conflict)]
        [InlineData(AccessError.Invalid, StatusCodes.Status400BadRequest)]
        public void OnException_WithAnAccessError_AnswersAProblemWithTheReason(AccessError error, int status)
        {
            var context = CreateContext(new AccessException(error, "The reason."));

            new AccessExceptionFilterAttribute().OnException(context);

            context.ExceptionHandled.Should().BeTrue();
            var result = context.Result.Should().BeOfType<ObjectResult>().Subject;
            result.StatusCode.Should().Be(status);
            result.Value.Should().BeOfType<ProblemDetails>().Which.Title.Should().Be("The reason.");
        }

        [Fact]
        public void OnException_WithAnotherError_LetsItGo()
        {
            var context = CreateContext(new InvalidOperationException());

            new AccessExceptionFilterAttribute().OnException(context);

            context.ExceptionHandled.Should().BeFalse();
            context.Result.Should().BeNull();
        }

        private static ExceptionContext CreateContext(Exception exception) =>
            new(new ActionContext(new DefaultHttpContext(), new RouteData(), new ActionDescriptor()), []) { Exception = exception };
    }
}
