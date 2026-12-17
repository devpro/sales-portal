using Devpro.SalesPortal.CrmAdapterWebApi.Access;
using Devpro.SalesPortal.SalesDomain.Access;
using MongoDB.Bson;

namespace Devpro.SalesPortal.CrmAdapterWebApi.UnitTests.Access
{
    /// <summary>
    /// Stores copies, so that a test sees only what the service saved, as with MongoDB.
    /// </summary>
    internal sealed class InMemoryUserRepository : IUserRepository
    {
        private readonly List<User> _users = [];

        public Task EnsureIndexesAsync() => Task.CompletedTask;

        public Task<User?> FindByIdAsync(string id)
        {
            return Task.FromResult(ObjectId.TryParse(id, out var objectId) ? Copy(_users.Find(x => x.Id == objectId)) : null);
        }

        public Task<User?> FindByEmailAsync(string email) => Task.FromResult(Copy(_users.Find(x => x.Email == email)));

        public Task<User?> FindByLinkHashAsync(string tokenHash) => Task.FromResult(Copy(_users.Find(x => x.Link?.TokenHash == tokenHash)));

        public Task<List<User>> FindAllAsync() => Task.FromResult(_users.Select(x => Copy(x)!).ToList());

        public Task<bool> AnyAdminAsync() => Task.FromResult(_users.Exists(x => x.Role == UserRole.Admin));

        public Task InsertAsync(User user)
        {
            user.Id = ObjectId.GenerateNewId();
            _users.Add(Copy(user)!);
            return Task.CompletedTask;
        }

        public Task ReplaceAsync(User user)
        {
            _users[_users.FindIndex(x => x.Id == user.Id)] = Copy(user)!;
            return Task.CompletedTask;
        }

        public Task DeleteAsync(ObjectId id)
        {
            _users.RemoveAll(x => x.Id == id);
            return Task.CompletedTask;
        }

        private static User? Copy(User? user) => user?.Clone();
    }
}
