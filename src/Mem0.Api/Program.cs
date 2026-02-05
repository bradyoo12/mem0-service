using Mem0.Core.Configuration;
using Mem0.Core.Interfaces;
using Mem0.Core.Services;
using Qdrant.Client;

var builder = WebApplication.CreateBuilder(args);

// Configuration
builder.Services.Configure<Mem0Configuration>(builder.Configuration.GetSection(Mem0Configuration.SectionName));

// Qdrant client
var qdrantConfig = builder.Configuration.GetSection("Mem0:Qdrant").Get<QdrantConfig>() ?? new();
builder.Services.AddSingleton(new QdrantClient(qdrantConfig.Host, qdrantConfig.Port));

// Services
builder.Services.AddHttpClient<IEmbeddingService, OpenAIEmbeddingService>();
builder.Services.AddScoped<IMemoryService, QdrantMemoryService>();

// Controllers & OpenAPI
builder.Services.AddControllers();
builder.Services.AddOpenApi();

// CORS
builder.Services.AddCors(options =>
{
    options.AddDefaultPolicy(policy =>
    {
        policy.AllowAnyOrigin()
              .AllowAnyHeader()
              .AllowAnyMethod();
    });
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

// Ensure Qdrant collection exists on startup
using (var scope = app.Services.CreateScope())
{
    var qdrantClient = scope.ServiceProvider.GetRequiredService<QdrantClient>();
    var config = builder.Configuration.GetSection(Mem0Configuration.SectionName).Get<Mem0Configuration>() ?? new();

    try
    {
        var collections = await qdrantClient.ListCollectionsAsync();
        if (!collections.Contains(config.Qdrant.CollectionName))
        {
            await qdrantClient.CreateCollectionAsync(
                config.Qdrant.CollectionName,
                new Qdrant.Client.Grpc.VectorParams
                {
                    Size = (ulong)config.Embedding.Dimensions,
                    Distance = Qdrant.Client.Grpc.Distance.Cosine
                });
        }
    }
    catch (Exception ex)
    {
        app.Logger.LogWarning(ex, "Could not initialize Qdrant collection. Ensure Qdrant is running.");
    }
}

app.UseCors();
app.MapControllers();

app.Run();
