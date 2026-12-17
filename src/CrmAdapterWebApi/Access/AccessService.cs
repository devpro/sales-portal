using System.Text.RegularExpressions;
using Devpro.SalesPortal.SalesDomain.Access;
using Microsoft.AspNetCore.Identity;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    /// <summary>
    /// Rules of the user access, kept apart from HTTP and MongoDB so that they are tested alone.
    /// </summary>
    public sealed partial class AccessService
    {
        private const int MaximumNameLength = 100;

        private const int FailuresBeforeLockout = 5;

        private static readonly TimeSpan s_lockoutDuration = TimeSpan.FromMinutes(15);

        private readonly IUserRepository _repository;

        private readonly IPasswordHasher<User> _passwordHasher;

        private readonly TimeProvider _timeProvider;

        private readonly AccessOptions _options;

        private readonly ILogger _logger;

        private readonly Lazy<string> _timingHash;

        public AccessService(IUserRepository repository, IPasswordHasher<User> passwordHasher, TimeProvider timeProvider, AccessOptions options, ILogger<AccessService> logger)
        {
            _repository = repository;
            _passwordHasher = passwordHasher;
            _timeProvider = timeProvider;
            _options = options;
            _logger = logger;
            _timingHash = new Lazy<string>(() => _passwordHasher.HashPassword(new User(), AccessTokens.Create()));
        }

        private DateTimeOffset Now => _timeProvider.GetUtcNow();

        public Task<List<User>> FindAllAsync() => _repository.FindAllAsync();

        public async Task<User?> SignInAsync(string email, string password)
        {
            var user = await _repository.FindByEmailAsync(NormalizeEmail(email));
            if (password.Length > PasswordPolicy.MaximumLength)
            {
                LogSignInRefused();
                return null;
            }

            if (user is null || user.IsDisabled || user.PasswordHash is null)
            {
                // checks a password anyway, so that the response time does not tell which emails have an account
                _passwordHasher.VerifyHashedPassword(new User(), _timingHash.Value, password);
                LogSignInRefused();
                return null;
            }

            if (user.LockedUntil > Now)
            {
                LogSignInRefused();
                return null;
            }

            var result = _passwordHasher.VerifyHashedPassword(user, user.PasswordHash, password);
            if (result == PasswordVerificationResult.Failed)
            {
                await RecordFailureAsync(user);
                return null;
            }

            if (result == PasswordVerificationResult.SuccessRehashNeeded)
            {
                user.PasswordHash = _passwordHasher.HashPassword(user, password);
            }

            user.FailedSignIns = 0;
            user.LockedUntil = null;
            user.LastSignInAt = Now;
            await _repository.ReplaceAsync(user);
            LogSignedIn(user.Id.ToString());
            return user;
        }

        public async Task<(User User, AccessLinkDto Link)> InviteAsync(string email, UserRole role, string invitedBy)
        {
            var normalizedEmail = NormalizeEmail(email);
            if (!IsEmail(normalizedEmail))
            {
                throw new AccessException(AccessError.Invalid, "The email is not valid.");
            }

            if (await _repository.FindByEmailAsync(normalizedEmail) is not null)
            {
                throw new AccessException(AccessError.Conflict, "A user with this email exists.");
            }

            var user = new User { Email = normalizedEmail, Role = role, InvitedBy = invitedBy, CreatedAt = Now, SecurityStamp = NewStamp() };
            var token = SetLink(user, AccessLinkKind.Invitation);
            await _repository.InsertAsync(user);
            LogLinkCreated(user.Id.ToString(), AccessLinkKind.Invitation);
            return (user, ToLinkDto(user, token));
        }

        public async Task<AccessLinkDto> CreateLinkAsync(string userId)
        {
            var user = await FindAsync(userId);
            if (user.IsDisabled)
            {
                throw new AccessException(AccessError.Conflict, "The user has no access.");
            }

            var kind = user.PasswordHash is null ? AccessLinkKind.Invitation : AccessLinkKind.Reset;
            var token = SetLink(user, kind);
            await _repository.ReplaceAsync(user);
            LogLinkCreated(userId, kind);
            return ToLinkDto(user, token);
        }

        public async Task<User?> FindByLinkAsync(string token)
        {
            if (string.IsNullOrEmpty(token))
            {
                return null;
            }

            var user = await _repository.FindByLinkHashAsync(AccessTokens.Hash(token));
            return user?.Link is null || user.IsDisabled || Now > user.Link.ExpiresAt ? null : user;
        }

        public async Task<User> AcceptInvitationAsync(string token, string name, string password)
        {
            var user = await FindByLinkAsync(token);
            if (user?.Link?.Kind != AccessLinkKind.Invitation)
            {
                throw new AccessException(AccessError.NotFound, "The link is not valid.");
            }

            var trimmedName = name.Trim();
            if (trimmedName.Length == 0 || trimmedName.Length > MaximumNameLength)
            {
                throw new AccessException(AccessError.Invalid, "The name is required.");
            }

            EnsurePasswordIsValid(password);
            user.Name = trimmedName;
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.Link = null;
            user.SecurityStamp = NewStamp();
            user.LastSignInAt = Now;
            await _repository.ReplaceAsync(user);
            LogInvitationAccepted(user.Id.ToString());
            return user;
        }

        public async Task ResetPasswordAsync(string token, string password)
        {
            var user = await FindByLinkAsync(token);
            if (user?.Link?.Kind != AccessLinkKind.Reset)
            {
                throw new AccessException(AccessError.NotFound, "The link is not valid.");
            }

            EnsurePasswordIsValid(password);
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            user.Link = null;
            user.SecurityStamp = NewStamp();
            user.FailedSignIns = 0;
            user.LockedUntil = null;
            await _repository.ReplaceAsync(user);
            LogPasswordReset(user.Id.ToString());
        }

        public async Task ChangeRoleAsync(string actorId, string userId, UserRole role)
        {
            EnsureNotSelf(actorId, userId, "The own role cannot be changed, so that an admin always remains.");
            var user = await FindAsync(userId);
            user.Role = role;
            await _repository.ReplaceAsync(user);
            LogRoleChanged(userId, role);
        }

        public async Task SetAccessAsync(string actorId, string userId, bool isEnabled)
        {
            EnsureNotSelf(actorId, userId, "The own access cannot be removed, so that an admin always remains.");
            var user = await FindAsync(userId);
            user.IsDisabled = !isEnabled;
            if (!isEnabled)
            {
                user.Link = null;
                user.SecurityStamp = NewStamp();
            }

            await _repository.ReplaceAsync(user);
            LogAccessChanged(userId, isEnabled);
        }

        public async Task RevokeInvitationAsync(string userId)
        {
            var user = await FindAsync(userId);
            if (user.Status != UserStatus.Invited)
            {
                throw new AccessException(AccessError.Conflict, "Only a pending invitation can be revoked.");
            }

            await _repository.DeleteAsync(user.Id);
            LogInvitationRevoked(userId);
        }

        public async Task<User?> FindSessionUserAsync(string userId, string securityStamp)
        {
            var user = await _repository.FindByIdAsync(userId);
            return user is null || user.IsDisabled || user.PasswordHash is null || user.SecurityStamp != securityStamp ? null : user;
        }

        public async Task<bool> EnsureInitialAdminAsync(string email, string password)
        {
            if (string.IsNullOrEmpty(email) && string.IsNullOrEmpty(password))
            {
                return false;
            }

            if (await _repository.AnyAdminAsync())
            {
                return false;
            }

            var normalizedEmail = NormalizeEmail(email);
            if (!IsEmail(normalizedEmail) || !PasswordPolicy.IsValid(password))
            {
                throw new InvalidOperationException($"The initial admin needs a valid email and a password of at least {PasswordPolicy.MinimumLength} characters.");
            }

            var user = new User { Email = normalizedEmail, Name = "Admin", Role = UserRole.Admin, CreatedAt = Now, SecurityStamp = NewStamp() };
            user.PasswordHash = _passwordHasher.HashPassword(user, password);
            await _repository.InsertAsync(user);
            LogInitialAdminCreated(user.Id.ToString());
            return true;
        }

        private static string NormalizeEmail(string email) => email.Trim().ToLowerInvariant();

        private static bool IsEmail(string email) => email.Length <= 254 && EmailRegex().IsMatch(email);

        private static string NewStamp() => Guid.NewGuid().ToString("N");

        private static void EnsureNotSelf(string actorId, string userId, string message)
        {
            if (actorId == userId)
            {
                throw new AccessException(AccessError.Conflict, message);
            }
        }

        private static void EnsurePasswordIsValid(string password)
        {
            if (!PasswordPolicy.IsValid(password))
            {
                throw new AccessException(AccessError.Invalid, $"The password needs at least {PasswordPolicy.MinimumLength} characters.");
            }
        }

        private static AccessLinkDto ToLinkDto(User user, string token) => new(user.Id.ToString(), user.Link!.Kind, token, user.Link.ExpiresAt);

        // locks the account for a while after several failures in a row, so that a password cannot be guessed by trying many
        private async Task RecordFailureAsync(User user)
        {
            user.FailedSignIns++;
            if (user.FailedSignIns >= FailuresBeforeLockout)
            {
                user.FailedSignIns = 0;
                user.LockedUntil = Now.Add(s_lockoutDuration);
                LogLockedOut(user.Id.ToString(), user.LockedUntil.Value);
            }
            else
            {
                LogSignInRefused();
            }

            await _repository.ReplaceAsync(user);
        }

        private async Task<User> FindAsync(string userId)
        {
            return await _repository.FindByIdAsync(userId) ?? throw new AccessException(AccessError.NotFound, "The user does not exist.");
        }

        // replaces any previous link, so that only the last one works
        private string SetLink(User user, AccessLinkKind kind)
        {
            var token = AccessTokens.Create();
            user.Link = new AccessLink(kind, AccessTokens.Hash(token), Now.Add(_options.LinkLifetime));
            return token;
        }

        [GeneratedRegex(@"^[^@\s]+@[^@\s]+\.[^@\s]+$", RegexOptions.None, 100)]
        private static partial Regex EmailRegex();

        [LoggerMessage(Level = LogLevel.Information, Message = "Sign-in refused")]
        private partial void LogSignInRefused();

        [LoggerMessage(Level = LogLevel.Warning, Message = "User {UserId} locked out until {LockedUntil} after repeated sign-in failures")]
        private partial void LogLockedOut(string userId, DateTimeOffset lockedUntil);

        [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} signed in")]
        private partial void LogSignedIn(string userId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Link {Kind} created for user {UserId}")]
        private partial void LogLinkCreated(string userId, AccessLinkKind kind);

        [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} accepted the invitation")]
        private partial void LogInvitationAccepted(string userId);

        [LoggerMessage(Level = LogLevel.Information, Message = "User {UserId} reset the password")]
        private partial void LogPasswordReset(string userId);

        [LoggerMessage(Level = LogLevel.Information, Message = "Role of user {UserId} changed to {Role}")]
        private partial void LogRoleChanged(string userId, UserRole role);

        [LoggerMessage(Level = LogLevel.Information, Message = "Access of user {UserId} set to {IsEnabled}")]
        private partial void LogAccessChanged(string userId, bool isEnabled);

        [LoggerMessage(Level = LogLevel.Information, Message = "Invitation of user {UserId} revoked")]
        private partial void LogInvitationRevoked(string userId);

        [LoggerMessage(Level = LogLevel.Warning, Message = "Initial admin {UserId} created from the configuration")]
        private partial void LogInitialAdminCreated(string userId);
    }
}
