namespace Devpro.SalesPortal.SalesDomain.Access
{
    /// <summary>
    /// Shared by the UI, which checks as the user types, and the API, which enforces it.
    /// </summary>
    public static class PasswordPolicy
    {
        public const int MinimumLength = 12;

        public const int MaximumLength = 256;

        public static bool IsValid(string? password)
        {
            return password is not null && password.Length >= MinimumLength && password.Length <= MaximumLength;
        }
    }
}
