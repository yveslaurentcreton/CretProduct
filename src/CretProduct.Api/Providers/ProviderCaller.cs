using System.Text.Json;
using Microsoft.Extensions.Options;

namespace Api.Providers;

internal sealed record ProviderReply<T>(T Content, IReadOnlyList<string> VisitedPages, ProviderUsage Usage);

internal sealed class ProviderCaller(IServiceProvider services, KeyProtector keys, IOptions<ProviderOptions> options)
{
    // An address may ignore the schema, so a missing property is refused here.
    private static readonly JsonSerializerOptions Strict = new(JsonSerializerDefaults.Web)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true,
    };

    private readonly IServiceProvider _services = services;
    private readonly KeyProtector _keys = keys;
    private readonly TimeSpan _timeout = TimeSpan.FromSeconds(options.Value.TimeoutSeconds);

    public async Task<ProviderReply<T>> AskAsync<T>(Provider provider, ProviderTask task, IProgress<int> searches, CancellationToken cancellationToken)
    {
        var client = _services.GetRequiredKeyedService<IProviderClient>(provider.Kind);
        var key = provider.ProtectedKey is null ? null : _keys.Unprotect(provider.ProtectedKey);
        var connection = new ProviderConnection(provider.Address, provider.Model, provider.Effort, key, provider.IsFast);
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        limited.CancelAfter(_timeout);
        try
        {
            var answer = await client.AskAsync(connection, task, searches, limited.Token);
            return new ProviderReply<T>(Read<T>(answer), answer.VisitedPages, answer.Usage);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new ProviderException($"The provider did not answer within {_timeout.TotalSeconds:0} seconds.");
        }
    }

    private static T Read<T>(ProviderAnswer answer)
    {
        try
        {
            return JsonSerializer.Deserialize<T>(answer.Json, Strict) ?? throw NotAsAsked(answer);
        }
        catch (JsonException exception)
        {
            throw NotAsAsked(answer, exception);
        }
    }

    private static ProviderException NotAsAsked(ProviderAnswer answer, Exception? exception = null) =>
        new("The provider's answer does not have the asked form.", exception) { Usage = answer.Usage };
}
