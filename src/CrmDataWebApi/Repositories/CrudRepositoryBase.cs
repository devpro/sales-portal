using Devpro.SalesPortal.CrmDataWebApi.Mapping;
using MongoDB.Bson;
using MongoDB.Driver;

namespace Devpro.SalesPortal.CrmDataWebApi.Repositories
{
    public abstract class CrudRepositoryBase<T, U> : MongoDbRepositoryBase, ICrudRepository<T>
        where T : class
        where U : class, IMongoDbEntity
    {
        protected IStorageMapper<T, U> Mapper { get; }

        protected CrudRepositoryBase(IMongoClientFactory mongoClientFactory, ILogger logger, MongoDbConfiguration configuration, IStorageMapper<T, U> mapper)
            : base(mongoClientFactory, logger, configuration)
        {
            Mapper = mapper;
        }

        public async Task<T?> FindOneAsync(string id)
        {
            var objectId = ParseObjectId(id);
            var collection = GetCollection<U>();
            var dbEntries = await collection.FindAsync(x => x.Id == objectId);
            var entity = await dbEntries.FirstOrDefaultAsync();
            return entity is null ? null : Mapper.ToDto(entity);
        }

        public async Task<List<T>> FindAllAsync()
        {
            var collection = GetCollection<U>();
            var dbEntries = await collection.FindAsync(new BsonDocument());
            return Mapper.ToDtos(await dbEntries.ToListAsync());
        }

        public async Task<T> CreateAsync(T input)
        {
            var collection = GetCollection<U>();
            var entity = Mapper.ToEntity(input);
            await collection.InsertOneAsync(entity);
            return Mapper.ToDto(entity);
        }

        public async Task UpdateAsync(string id, T input)
        {
            var objectId = ParseObjectId(id);
            var entity = Mapper.ToEntity(input);
            await GetCollection<U>().ReplaceOneAsync(x => x.Id == objectId, entity);
        }

        public async Task DeleteAsync(string id)
        {
            var objectId = ParseObjectId(id);
            await GetCollection<U>().DeleteOneAsync(x => x.Id == objectId);
        }

        protected static ObjectId ParseObjectId(string id)
        {
            if (string.IsNullOrEmpty(id) || !ObjectId.TryParse(id, out var objectId))
            {
                throw new ArgumentException($"{id} is not a valid object id.", nameof(id));
            }

            return objectId;
        }
    }
}
