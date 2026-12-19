namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public enum AccessError
    {
        NotFound,
        Conflict,
        Invalid
    }

    public class AccessException(AccessError error, string message) : Exception(message)
    {
        public AccessError Error { get; } = error;
    }
}
