using MongoDB.Bson;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Access
{
    public interface IUserRepository
    {
        Task EnsureIndexesAsync();

        Task<User?> FindByIdAsync(string id);

        Task<User?> FindByEmailAsync(string email);

        Task<User?> FindByLinkHashAsync(string tokenHash);

        Task<List<User>> FindAllAsync();

        Task<bool> AnyAdminAsync();

        Task InsertAsync(User user);

        Task ReplaceAsync(User user);

        Task DeleteAsync(ObjectId id);
    }
}
