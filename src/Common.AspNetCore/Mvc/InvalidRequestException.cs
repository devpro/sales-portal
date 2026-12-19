using System;

namespace Devpro.Common.AspNetCore.Mvc
{
    /// <summary>
    /// The input of the caller is not valid, which <see cref="InvalidRequestExceptionFilterAttribute"/> answers with a 400 status.
    /// </summary>
    public class InvalidRequestException(string message) : Exception(message)
    {
    }
}
