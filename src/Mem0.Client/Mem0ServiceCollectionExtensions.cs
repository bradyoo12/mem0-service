using Microsoft.Extensions.DependencyInjection;

namespace Mem0.Client;

public static class Mem0ServiceCollectionExtensions
{
    public static IServiceCollection AddMem0Client(this IServiceCollection services, string baseUrl)
    {
        services.AddHttpClient<Mem0Client>(client =>
        {
            client.BaseAddress = new Uri(baseUrl);
        });
        return services;
    }
}
