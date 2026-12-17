using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method)]
    public sealed class AccessExceptionFilterAttribute : ExceptionFilterAttribute
    {
        public override void OnException(ExceptionContext context)
        {
            if (context.Exception is not AccessException exception)
            {
                return;
            }

            var status = exception.Error switch
            {
                AccessError.NotFound => StatusCodes.Status404NotFound,
                AccessError.Conflict => StatusCodes.Status409Conflict,
                _ => StatusCodes.Status400BadRequest
            };
            context.Result = new ObjectResult(new ProblemDetails { Status = status, Title = exception.Message }) { StatusCode = status };
            context.ExceptionHandled = true;
        }
    }
}
