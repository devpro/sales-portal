var builder = WebApplication.CreateBuilder(args);
var configuration = new ApplicationConfiguration(builder.Configuration);

builder.Services.AddInfrastructure(configuration.MongoDbConfiguration);
builder.Services.AddMapping();
builder.Services.AddDefaultServices(configuration, builder.Logging);

var app = builder.Build();
app.AddDefaultMiddlewares(configuration);

await app.RunAsync();
