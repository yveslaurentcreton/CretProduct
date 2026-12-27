using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Api.Providers.Codex;

internal sealed partial class CodexClient(IOptions<CodexOptions> options, ILogger<CodexClient> logger) : IProviderClient
{
    // Web pages end up in the prompt and could ask for anything. Without these tools there is nothing on this machine
    // that a page could have read or run.
    private static readonly string[] UnneededTools = ["shell_tool", "unified_exec", "view_image", "apps", "plugins"];

    private readonly CodexOptions _options = options.Value;
    private readonly ILogger<CodexClient> _logger = logger;

    public async Task<ProviderAnswer> AskAsync(ProviderConnection connection, ProviderTask task, IProgress<int> searches, CancellationToken cancellationToken)
    {
        if (!_options.Enabled)
        {
            throw new ProviderException("Codex is turned off in the settings of this service.");
        }

        var directory = Directory.CreateTempSubdirectory("lookup-");
        try
        {
            return await RunAsync(connection, task, new CodexEvents(searches), directory.FullName, cancellationToken);
        }
        finally
        {
            directory.Delete(recursive: true);
        }
    }

    private async Task<ProviderAnswer> RunAsync(ProviderConnection connection, ProviderTask task, CodexEvents events, string directory, CancellationToken cancellationToken)
    {
        var schemaFile = Path.Combine(directory, "schema.json");
        var answerFile = Path.Combine(directory, "answer.json");
        var workDirectory = Directory.CreateDirectory(Path.Combine(directory, "work")).FullName;
        await File.WriteAllTextAsync(schemaFile, task.Schema.ToJsonString(), cancellationToken);
        var outcome = await StartAsync(ProcessFor(connection, task, schemaFile, answerFile, workDirectory), events, cancellationToken);
        if (outcome.ExitCode != 0 || !File.Exists(answerFile))
        {
            LogFailed(outcome.ExitCode, events.Error);
            throw new ProviderException(ReasonOf($"{events.Error}\n{outcome.Errors}", outcome.ExitCode)) { Usage = events.Usage };
        }

        // Without its search tool Codex still ends well, with an empty answer. That is a failure and not "nothing found".
        if (task.SearchesWeb && events.Usage.Searches == 0)
        {
            throw new ProviderException("Codex answered without searching the web.") { Usage = events.Usage };
        }

        return new ProviderAnswer(await File.ReadAllTextAsync(answerFile, cancellationToken), events.VisitedPages, events.Usage);
    }

    private static async Task<ProcessOutcome> StartAsync(ProcessTask process, CodexEvents events, CancellationToken cancellationToken)
    {
        try
        {
            return await ProcessRunner.RunAsync(process, events.Read, cancellationToken);
        }
        catch (Win32Exception exception)
        {
            throw new ProviderException("Codex is not installed where the service looks for it.", exception);
        }
    }

    private ProcessTask ProcessFor(ProviderConnection connection, ProviderTask task, string schemaFile, string answerFile, string workDirectory) => new()
    {
        Executable = _options.Executable,
        Arguments =
        [
            "exec", "--json", "--ephemeral", "--ignore-user-config", "--ignore-rules", "--skip-git-repo-check", "--no-subagents",
            "--sandbox", "read-only",
            .. UnneededTools.SelectMany(tool => new[] { "--disable", tool }),
            "--web-search", task.SearchesWeb ? "live" : "disabled",
            "--effort", connection.Effort.ToString().ToLowerInvariant(),
            .. connection.IsFast ? new[] { "--service-tier", "fast" } : [],
            "--model", connection.Model,
            "--cd", workDirectory,
            "--output-schema", schemaFile,
            "--output-last-message", answerFile,
            .. task.Pictures.Select(picture => $"--image={picture}"),
            "-",
        ],
        Directory = workDirectory,
        Environment = _options.Environment,
        Input = $"{task.Instructions}\n\n{task.Input}",
    };

    private static string ReasonOf(string text, int exitCode)
    {
        if (LoginProblem().IsMatch(text))
        {
            return "Codex is not signed in, or its login has expired. Sign in under Providers.";
        }

        return LimitReached().IsMatch(text) ? "The usage limit of the subscription is reached." : $"Codex stopped with code {exitCode}.";
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Codex stopped with code {ExitCode}: {Error}")]
    private partial void LogFailed(int exitCode, string? error);

    [GeneratedRegex(@"\b401\b|unauthori[sz]ed|not logged in|(log|sign) in again|token (has )?expired|refresh token", RegexOptions.IgnoreCase)]
    private static partial Regex LoginProblem();

    [GeneratedRegex(@"\b429\b|usage limit|rate limit|too many requests", RegexOptions.IgnoreCase)]
    private static partial Regex LimitReached();
}
