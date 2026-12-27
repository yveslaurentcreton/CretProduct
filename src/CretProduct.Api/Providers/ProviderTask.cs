using System.Text.Json.Nodes;

namespace Api.Providers;

internal sealed record ProviderConnection(string? Address, string Model, ProviderEffort Effort, string? Key, bool IsFast = false);

// Country: two letters, for search results from there.
internal sealed record ProviderTask(string Name, string Instructions, string Input, JsonObject Schema, string? Country)
{
    // Files on this machine. A task with pictures is about what they show, so it does not search the web.
    public IReadOnlyList<string> Pictures { get; init; } = [];

    public bool SearchesWeb => Pictures.Count == 0;
}

// Json matches the schema of the task. VisitedPages are the addresses that the provider's own search returned or opened.
internal sealed record ProviderAnswer(string Json, IReadOnlyList<string> VisitedPages, ProviderUsage Usage);

internal sealed record ProviderUsage(long InputTokens, long OutputTokens, int Searches)
{
    public static ProviderUsage None { get; } = new(0, 0, 0);

    public ProviderUsage Add(ProviderUsage other) =>
        new(InputTokens + other.InputTokens, OutputTokens + other.OutputTokens, Searches + other.Searches);
}
