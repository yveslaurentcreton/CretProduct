namespace Api.Pages;

internal static class PageServices
{
    // Most pages come within three seconds, and one slow page would keep the whole answer waiting.
    private static readonly TimeSpan Patience = TimeSpan.FromSeconds(6);

    public static IServiceCollection AddPages(this IServiceCollection services)
    {
        services.AddHttpClient<PublicWebClient>(http =>
            {
                http.Timeout = Patience;
                http.DefaultRequestHeaders.UserAgent.ParseAdd("Mozilla/5.0 (compatible; ProductPageReader/1.0)");
                http.DefaultRequestHeaders.Accept.ParseAdd("text/html,application/xhtml+xml,image/webp,image/*;q=0.8,*/*;q=0.5");
                http.DefaultRequestHeaders.AcceptLanguage.ParseAdd("en,nl;q=0.8,fr;q=0.7,de;q=0.6");
            })
            .ConfigurePrimaryHttpMessageHandler(PublicAddress.CreateHandler);
        services.AddTransient<PageReader>();
        services.AddTransient<ImageStore>();
        return services;
    }
}
