using Microsoft.AspNetCore.DataProtection;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace Api.Data;

internal static class DataServices
{
    public static IServiceCollection AddData(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddOptions<DataOptions>().BindConfiguration(DataOptions.Section).ValidateDataAnnotations().ValidateOnStart();
        services.AddDbContext<LookupDbContext>((provider, options) => options.UseSqlite(
            $"Data Source={provider.GetRequiredService<IOptions<DataOptions>>().Value.DatabaseFile}",
            sqlite => sqlite.UseQuerySplittingBehavior(QuerySplittingBehavior.SplitQuery)));

        // The name keeps the stored keys readable when the application moves to another folder.
        var data = configuration.GetSection(DataOptions.Section).Get<DataOptions>() ?? new DataOptions();
        services.AddDataProtection().SetApplicationName("lookups").PersistKeysToFileSystem(new DirectoryInfo(data.KeyDirectory));
        return services;
    }

    public static async Task MigrateDatabaseAsync(this WebApplication app)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(app.Services.GetRequiredService<IOptions<DataOptions>>().Value.DatabaseFile)!);
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LookupDbContext>().Database.MigrateAsync();
    }
}
