namespace Api.Providers;

internal enum ProviderKind
{
    OpenAi,
    Claude,
    Codex,
}

// How long a model may think. More is slower and costs more.
internal enum ProviderEffort
{
    Low,
    Medium,
    High,
}
