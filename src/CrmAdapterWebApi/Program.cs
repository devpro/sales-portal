using Devpro.SalesPortal.CrmAdapterWebApi.Access;

// creates the builder
var builder = WebApplication.CreateBuilder(args);
var configuration = new ApplicationConfiguration(builder.Configuration);

// add services to the container
builder.Services.AddInfrastructure(configuration);
builder.Services.AddAccess(configuration.MongoDbConfiguration, configuration.AccessOptions);
builder.Services.AddDefaultServices(configuration, builder.Logging);

// create the application and configures the HTTP request pipeline
var app = builder.Build();
app.AddDefaultMiddlewares(configuration);
app.UseRateLimiter();

// runs the application
await app.RunAsync();
