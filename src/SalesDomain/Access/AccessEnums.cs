using System.Text.Json.Serialization;

namespace Devpro.SalesPortal.SalesDomain.Access
{
    [JsonConverter(typeof(JsonStringEnumConverter<UserRole>))]
    public enum UserRole
    {
        User,
        Admin
    }

    [JsonConverter(typeof(JsonStringEnumConverter<UserStatus>))]
    public enum UserStatus
    {
        Active,
        Invited,
        ResetPending,
        Disabled
    }

    [JsonConverter(typeof(JsonStringEnumConverter<AccessLinkKind>))]
    public enum AccessLinkKind
    {
        Invitation,
        Reset
    }
}
