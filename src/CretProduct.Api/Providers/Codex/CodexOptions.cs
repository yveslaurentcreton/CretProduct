namespace Api.Providers.Codex;

// Codex runs with someone's own ChatGPT login, so it is off unless that person turns it on.
internal sealed class CodexOptions
{
    public const string Section = "Codex";

    public bool Enabled { get; set; }

    public string Executable { get; set; } = "codex";

    // Folder with the login. Empty for the one of the user who runs the service.
    public string? Home { get; set; }

    public IReadOnlyDictionary<string, string> Environment =>
        string.IsNullOrWhiteSpace(Home) ? new Dictionary<string, string>() : new Dictionary<string, string> { ["CODEX_HOME"] = Home };
}
