using System.Net;

namespace Devpro.SalesPortal.CrmAdapterWebApi.Repositories
{
    /// <summary>
    /// References:
    /// - https://github.com/davidfowl/TodoApi/blob/main/Todo.Web/Client/TodoClient.cs
    /// - https://github.com/devpro/almops/blob/master/src/AzureDevOpsComponent.Infrastructure.RestApi/Repositories/RepositoryBase.cs
    /// - https://github.com/devpro/withywoods/blob/master/src/Net.Http/HttpRepositoryBase.cs
    /// </summary>
    /// <typeparam name="T"></typeparam>
    public abstract class CrudRepositoryBase<T> : ICrudRepository<T>
    {
        protected CrudRepositoryBase(ILogger logger, HttpClient client)
        {
            Logger = logger;
            Client = client;
        }
        protected ILogger Logger { get; }

        protected HttpClient Client { get; }

        protected abstract string ResourceName { get; }

        public async Task<T?> FindOneAsync(string id)
        {
            var response = await Client.GetAsync($"/{ResourceName}/{id}");
            if (response.StatusCode == HttpStatusCode.NotFound)
            {
                // returns no item instead of an error, so that the controller answers 404 too
                return default;
            }

            EnsureSuccess(response);

            return await response.Content.ReadFromJsonAsync<T>();
        }

        public async Task<List<T>> FindAllAsync()
        {
            var response = await Client.GetAsync($"/{ResourceName}");
            EnsureSuccess(response);

            return await response.Content.ReadFromJsonAsync<List<T>>() ?? [];
        }

        public async Task<T> CreateAsync(T input)
        {
            var response = await Client.PostAsJsonAsync($"/{ResourceName}", input);
            EnsureSuccess(response);

            return await response.Content.ReadFromJsonAsync<T>() ?? throw new InvalidOperationException("Successful creation but no data received in return");
        }

        public async Task UpdateAsync(string id, T input)
        {
            var response = await Client.PutAsJsonAsync($"/{ResourceName}/{id}", input);
            EnsureSuccess(response);
        }

        public async Task DeleteAsync(string id)
        {
            var response = await Client.DeleteAsync($"/{ResourceName}/{id}");
            EnsureSuccess(response);
        }

        private static void EnsureSuccess(HttpResponseMessage response)
        {
            if (response.StatusCode == HttpStatusCode.BadRequest)
            {
                // keeps the 400 status, because the input comes from the caller of this API
                throw new InvalidRequestException("The CRM Data API refused the request as not valid.");
            }

            response.EnsureSuccessStatusCode();
        }
    }
}
