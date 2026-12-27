using Api.Lookups.Covers;
using Api.Lookups.Documents;
using Api.Lookups.Evidence;

namespace Api.Lookups;

internal static class LookupServices
{
    public static IServiceCollection AddLookups(this IServiceCollection services)
    {
        services.AddOptions<LookupOptions>().BindConfiguration(LookupOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<LookupQueue>();
        services.AddSingleton<LookupProgress>();
        services.AddSingleton<StartLookupGate>();
        services.AddScoped<StartLookup>();
        services.AddScoped<RunLookup>();
        services.AddScoped<StoreProduct>();
        services.AddScoped<LookupDocuments>();
        services.AddScoped<EvidenceCollector>();
        services.AddScoped<PictureCollector>();
        services.AddScoped<CoverFinder>();
        services.AddTransient<CoverDatabase>();
        services.AddHostedService<LookupWorker>();
        return services;
    }
}
