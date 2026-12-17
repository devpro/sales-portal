using Devpro.Common.MongoDb;
using Devpro.SalesPortal.SalesDomain.Access;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public sealed class UserRepository(IMongoClientFactory mongoClientFactory, ILogger<UserRepository> logger, MongoDbConfiguration configuration)
        : MongoDbRepositoryBase(mongoClientFactory, logger, configuration), IUserRepository
    {
        protected override string CollectionName => "users";

        public async Task EnsureIndexesAsync()
        {
            var keys = Builders<User>.IndexKeys;
            await GetCollection<User>().Indexes.CreateManyAsync(
            [
                new CreateIndexModel<User>(keys.Ascending(x => x.Email), new CreateIndexOptions { Unique = true }),
                new CreateIndexModel<User>(keys.Ascending(x => x.Link!.TokenHash), new CreateIndexOptions { Sparse = true })
            ]);
        }

        public async Task<User?> FindByIdAsync(string id)
        {
            if (!ObjectId.TryParse(id, out var objectId))
            {
                return null;
            }

            return await GetCollection<User>().Find(x => x.Id == objectId).FirstOrDefaultAsync();
        }

        public async Task<User?> FindByEmailAsync(string email)
        {
            return await GetCollection<User>().Find(x => x.Email == email).FirstOrDefaultAsync();
        }

        public async Task<User?> FindByLinkHashAsync(string tokenHash)
        {
            return await GetCollection<User>().Find(x => x.Link!.TokenHash == tokenHash).FirstOrDefaultAsync();
        }

        public async Task<List<User>> FindAllAsync()
        {
            return await GetCollection<User>().Find(FilterDefinition<User>.Empty).ToListAsync();
        }

        public async Task<bool> AnyAdminAsync()
        {
            return await GetCollection<User>().Find(x => x.Role == UserRole.Admin).AnyAsync();
        }

        public Task InsertAsync(User user) => GetCollection<User>().InsertOneAsync(user);

        public Task ReplaceAsync(User user) => GetCollection<User>().ReplaceOneAsync(x => x.Id == user.Id, user);

        public Task DeleteAsync(ObjectId id) => GetCollection<User>().DeleteOneAsync(x => x.Id == id);
    }
}
