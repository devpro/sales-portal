using Devpro.Common.MongoDb;
using Devpro.SalesPortal.SalesDomain.Access;
using MongoDB.Bson;
using MongoDB.Bson.Serialization.Attributes;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public class User : IMongoDbEntity
    {
        [BsonId]
        public ObjectId Id { get; set; }

        public string Email { get; set; } = string.Empty;

        public string Name { get; set; } = string.Empty;

        public UserRole Role { get; set; }

        public string? PasswordHash { get; set; }

        public bool IsDisabled { get; set; }

        public AccessLink? Link { get; set; }

        /// <summary>
        /// Changes when every session of the user must end: a password reset, or the end of the access.
        /// </summary>
        public string SecurityStamp { get; set; } = string.Empty;

        public string InvitedBy { get; set; } = string.Empty;

        public DateTimeOffset CreatedAt { get; set; }

        public DateTimeOffset? LastSignInAt { get; set; }

        public int FailedSignIns { get; set; }

        public DateTimeOffset? LockedUntil { get; set; }

        [BsonIgnore]
        public UserStatus Status
        {
            get
            {
                if (IsDisabled)
                {
                    return UserStatus.Disabled;
                }

                if (PasswordHash is null)
                {
                    return UserStatus.Invited;
                }

                return Link?.Kind == AccessLinkKind.Reset ? UserStatus.ResetPending : UserStatus.Active;
            }
        }

        public User Clone() => (User)MemberwiseClone();
    }

    /// <summary>
    /// Keeps the hash of the token only, so that a copy of the database gives no working link.
    /// </summary>
    public record AccessLink(AccessLinkKind Kind, string TokenHash, DateTimeOffset ExpiresAt);
}
