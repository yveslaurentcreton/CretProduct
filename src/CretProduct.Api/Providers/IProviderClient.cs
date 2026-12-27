namespace Api.Providers;

internal interface IProviderClient
{
    // Reports the number of web searches so far while the provider works.
    Task<ProviderAnswer> AskAsync(ProviderConnection connection, ProviderTask task, IProgress<int> searches, CancellationToken cancellationToken);
}
