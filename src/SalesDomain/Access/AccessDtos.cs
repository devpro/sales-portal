using System;

namespace Devpro.SalesPortal.SalesDomain.Access
{
    public record SignInRequest(string Email, string Password);

    public record CurrentUserDto(string Id, string Email, string Name, UserRole Role);

    public record UserDto(string Id, string Email, string Name, UserRole Role, UserStatus Status, DateTimeOffset? LastSignInAt, DateTimeOffset? LinkExpiresAt, DateTimeOffset? LockedUntil);

    public record InvitationRequest(string Email, UserRole Role);

    public record RoleChangeRequest(UserRole Role);

    public record AccessChangeRequest(bool IsEnabled);

    /// <summary>
    /// The only time the token is readable, because the API keeps its hash only.
    /// </summary>
    public record AccessLinkDto(string UserId, AccessLinkKind Kind, string Token, DateTimeOffset ExpiresAt);

    public record AccessLinkInfoDto(AccessLinkKind Kind, string Email, UserRole Role, string InvitedBy);

    public record AcceptInvitationRequest(string Token, string Name, string Password);

    public record CompleteResetRequest(string Token, string Password);
}
