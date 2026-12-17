using Microsoft.Extensions.Logging;
using MongoDB.Driver;

namespace Devpro.Common.MongoDb
{
    public abstract partial class MongoDbRepositoryBase
    {
        private readonly IMongoClientFactory _mongoClientFactory;

        private readonly ILogger _logger;

        private readonly MongoDbConfiguration _configuration;

        private readonly MongoClient _mongoClient;

        private readonly IMongoDatabase _mongoDatabase;

        protected MongoDbRepositoryBase(IMongoClientFactory mongoClientFactory, ILogger logger, MongoDbConfiguration configuration)
        {
            _mongoClientFactory = mongoClientFactory;
            _logger = logger;
            _configuration = configuration;

            LogConnectionOpening();
            _mongoClient = _mongoClientFactory.CreateClient(_configuration.ConnectionString);
            LogDatabaseGetting(_configuration.DatabaseName);
            _mongoDatabase = _mongoClient.GetDatabase(_configuration.DatabaseName);
        }

        protected abstract string CollectionName { get; }

        protected IMongoCollection<T> GetCollection<T>()
        {
            return _mongoDatabase.GetCollection<T>(CollectionName);
        }

        [LoggerMessage(Level = LogLevel.Debug, Message = "Opening connection to MongoDB")]
        private partial void LogConnectionOpening();

        [LoggerMessage(Level = LogLevel.Debug, Message = "Getting database {DatabaseName}")]
        private partial void LogDatabaseGetting(string databaseName);
    }
}
