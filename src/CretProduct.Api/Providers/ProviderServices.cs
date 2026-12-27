using System.Threading.RateLimiting;
using Api.Providers.Claude;
using Api.Providers.Codex;
using Api.Providers.OpenAi;

namespace Api.Providers;

internal static class ProviderServices
{
    private const int TestsPerHour = 20;

    public static IServiceCollection AddProviders(this IServiceCollection services)
    {
        services.AddOptions<ProviderOptions>().BindConfiguration(ProviderOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        services.AddSingleton<KeyProtector>();
        services.AddScoped<ManageProviders>();
        services.AddScoped<ProviderCaller>();
        services.AddScoped<TestProvider>();

        services.AddOptions<CodexOptions>().BindConfiguration(CodexOptions.Section);
        services.AddSingleton<CodexLogin>();

        // The caller limits the time: a provider that searches the web may take minutes.
        services.AddHttpClient<ResponsesClient>(http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddHttpClient(nameof(ClaudeClient), http => http.Timeout = Timeout.InfiniteTimeSpan);
        services.AddKeyedTransient<IProviderClient>(ProviderKind.OpenAi, (provider, _) => provider.GetRequiredService<ResponsesClient>());
        services.AddKeyedSingleton<IProviderClient, ClaudeClient>(ProviderKind.Claude);
        services.AddKeyedSingleton<IProviderClient, CodexClient>(ProviderKind.Codex);

        // A test costs money as well.
        services.AddRateLimiter(limiter =>
        {
            limiter.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            limiter.AddPolicy(ProviderEndpoints.TestLimit, _ => RateLimitPartition.GetFixedWindowLimiter(
                ProviderEndpoints.TestLimit,
                _ => new FixedWindowRateLimiterOptions { PermitLimit = TestsPerHour, Window = TimeSpan.FromHours(1) }));
        });
        return services;
    }
}
