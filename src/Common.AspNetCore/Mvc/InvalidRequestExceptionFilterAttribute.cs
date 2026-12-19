using System;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Devpro.Common.AspNetCore.Mvc
{
    /// <summary>
    /// Answer an <see cref="InvalidRequestException"/> with a 400 status, because an unhandled exception is a 500 status.
    /// </summary>
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class InvalidRequestExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is not InvalidRequestException exception)
            {
                return;
            }

            context.Result = new BadRequestObjectResult(new ProblemDetails
            {
                Status = StatusCodes.Status400BadRequest,
                Title = "Bad Request",
                Detail = exception.Message
            });
            context.ExceptionHandled = true;
        }
    }
}
