using Microsoft.EntityFrameworkCore;

namespace Api.Lookups;

internal static class LookupQueries
{
    public static Task<int> CountPaidSinceAsync(this IQueryable<Lookup> lookups, DateTimeOffset since, CancellationToken cancellationToken) =>
        lookups.CountAsync(lookup => !lookup.IsFromStorage && lookup.CreatedAt > since, cancellationToken);
}
