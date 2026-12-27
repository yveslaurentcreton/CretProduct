using System.ComponentModel;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;

namespace Api.Providers.Codex;

internal enum CodexLoginState
{
    SignedOut,
    Waiting,
    SignedIn,
}

// While it waits: the page to open and the code to enter there. Error says why the last attempt failed.
internal sealed record CodexLoginStatus(CodexLoginState State, string? Address = null, string? Code = null, string? Error = null);

// Signs Codex in with a code that its owner confirms in a browser, so no password passes through this service.
internal sealed partial class CodexLogin(IOptions<CodexOptions> options, IHostApplicationLifetime application, ILogger<CodexLogin> logger) : IDisposable
{
    private const string NotInTime = "The code was not confirmed in time.";

    // A code is valid for fifteen minutes.
    private static readonly TimeSpan Patience = TimeSpan.FromMinutes(16);

    private readonly CodexOptions _options = options.Value;
    private readonly IHostApplicationLifetime _application = application;
    private readonly ILogger<CodexLogin> _logger = logger;
    private readonly SemaphoreSlim _turn = new(1);
    private volatile CodexLoginStatus? _waiting;
    private volatile string? _error;

    public async Task<CodexLoginStatus> ReadAsync(CancellationToken cancellationToken)
    {
        if (_waiting is { } waiting)
        {
            return waiting;
        }

        try
        {
            var outcome = await ProcessRunner.RunAsync(TaskFor("login", "status"), _ => { }, cancellationToken);
            return outcome.ExitCode == 0 ? new CodexLoginStatus(CodexLoginState.SignedIn) : new CodexLoginStatus(CodexLoginState.SignedOut, Error: _error);
        }
        catch (Win32Exception)
        {
            return new CodexLoginStatus(CodexLoginState.SignedOut, Error: "Codex is not installed where the service looks for it.");
        }
    }

    // Returns as soon as there is a code. Codex itself waits in the background until the code is confirmed or expires.
    public async Task<CodexLoginStatus> StartAsync(CancellationToken cancellationToken)
    {
        await _turn.WaitAsync(cancellationToken);
        try
        {
            if (_waiting is null)
            {
                _error = null;
                var code = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
                _ = WaitForConfirmationAsync(code);
                await code.Task.WaitAsync(cancellationToken);
            }
        }
        finally
        {
            _turn.Release();
        }

        return await ReadAsync(cancellationToken);
    }

    public void Dispose() => _turn.Dispose();

    private async Task WaitForConfirmationAsync(TaskCompletionSource codeShown)
    {
        using var limited = CancellationTokenSource.CreateLinkedTokenSource(_application.ApplicationStopping);
        limited.CancelAfter(Patience);
        string? address = null;
        try
        {
            var outcome = await ProcessRunner.RunAsync(TaskFor("login", "--device-auth"), Read, limited.Token);
            if (outcome.ExitCode != 0)
            {
                LogFailed(outcome.ExitCode);
                var reason = LastLineOf(outcome.Errors) ?? "Codex could not sign in.";
                _error = reason.Contains("timed out", StringComparison.OrdinalIgnoreCase) ? NotInTime : reason;
            }
        }
        catch (OperationCanceledException)
        {
            _error = NotInTime;
        }
        catch (Win32Exception)
        {
            _error = "Codex is not installed where the service looks for it.";
        }
        finally
        {
            _waiting = null;
            codeShown.TrySetResult();
        }

        void Read(string line)
        {
            var text = Colours().Replace(line, "").Trim();
            address ??= WebAddress().Match(text) is { Success: true } found ? found.Value : null;
            if (address is not null && OneTimeCode().IsMatch(text))
            {
                _waiting = new CodexLoginStatus(CodexLoginState.Waiting, address, text);
                codeShown.TrySetResult();
            }
        }
    }

    private static string? LastLineOf(string text) =>
        Colours().Replace(text, "").Split('\n', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).LastOrDefault();

    private ProcessTask TaskFor(params string[] arguments) => new()
    {
        Executable = _options.Executable,
        Arguments = arguments,
        Directory = Path.GetTempPath(),
        Environment = _options.Environment,
        Input = "",
    };

    [LoggerMessage(Level = LogLevel.Warning, Message = "Signing in to Codex stopped with code {ExitCode}.")]
    private partial void LogFailed(int exitCode);

    [GeneratedRegex(@"\x1B\[[0-9;]*m")]
    private static partial Regex Colours();

    [GeneratedRegex(@"https://\S+")]
    private static partial Regex WebAddress();

    [GeneratedRegex(@"^[A-Z0-9]{4}-[A-Z0-9]{4,6}$")]
    private static partial Regex OneTimeCode();
}
