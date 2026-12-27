using System.Diagnostics;
using System.Runtime.InteropServices;
using System.Text;

namespace Api.Providers.Codex;

internal sealed record ProcessTask
{
    public required string Executable { get; init; }

    public required IReadOnlyList<string> Arguments { get; init; }

    public required string Directory { get; init; }

    public required IReadOnlyDictionary<string, string> Environment { get; init; }

    public required string Input { get; init; }
}

internal sealed record ProcessOutcome(int ExitCode, string Output, string Errors);

// Runs a program in a process group of its own, so that what it leaves behind stops with it.
internal static partial class ProcessRunner
{
    private const int KillSignal = 9;
    private const int MaximumErrorLength = 64 * 1024;

    // A process that outlives the program can keep its output open for ever.
    private static readonly TimeSpan OutputPatience = TimeSpan.FromSeconds(2);

    private static readonly string? GroupLeader = OperatingSystem.IsLinux() ? Array.Find(["/usr/bin/setsid", "/bin/setsid"], File.Exists) : null;

    public static async Task<ProcessOutcome> RunAsync(ProcessTask task, Action<string> onOutputLine, CancellationToken cancellationToken)
    {
        using var process = new Process { StartInfo = StartInfoFor(task) };
        var output = new StringBuilder();
        var errors = new StringBuilder();
        process.OutputDataReceived += (_, line) => Collect(line.Data, output, int.MaxValue, onOutputLine);
        process.ErrorDataReceived += (_, line) => Collect(line.Data, errors, MaximumErrorLength, onLine: null);
        process.Start();
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
        try
        {
            await WriteInputAsync(process, task.Input, cancellationToken);
            await WaitForExitAsync(process, cancellationToken);
            return new ProcessOutcome(process.ExitCode, Read(output), Read(errors));
        }
        finally
        {
            Stop(process);
        }
    }

    private static ProcessStartInfo StartInfoFor(ProcessTask task)
    {
        string[] command = GroupLeader is null ? [task.Executable, .. task.Arguments] : [GroupLeader, "--wait", task.Executable, .. task.Arguments];
        var info = new ProcessStartInfo(command[0], command[1..])
        {
            WorkingDirectory = task.Directory,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
        };
        foreach (var (name, value) in task.Environment)
        {
            info.Environment[name] = value;
        }

        return info;
    }

    private static void Collect(string? line, StringBuilder text, int maximumLength, Action<string>? onLine)
    {
        if (line is null)
        {
            return;
        }

        lock (text)
        {
            text.AppendLine(line);
            if (text.Length > maximumLength)
            {
                text.Remove(0, text.Length - maximumLength);
            }
        }

        onLine?.Invoke(line);
    }

    private static string Read(StringBuilder text)
    {
        lock (text)
        {
            return text.ToString();
        }
    }

    private static async Task WriteInputAsync(Process process, string input, CancellationToken cancellationToken)
    {
        try
        {
            await process.StandardInput.WriteAsync(input.AsMemory(), cancellationToken);
            process.StandardInput.Close();
        }
        catch (IOException)
        {
            // The program stopped before it read its input. Its exit code says why.
        }
    }

    // Waiting for the exit includes waiting for the end of the output, which a process left behind can hold open.
    private static async Task WaitForExitAsync(Process process, CancellationToken cancellationToken)
    {
        var exit = process.WaitForExitAsync(cancellationToken);
        while (!process.HasExited)
        {
            if (await Task.WhenAny(exit, Task.Delay(100, cancellationToken)) == exit)
            {
                break;
            }
        }

        cancellationToken.ThrowIfCancellationRequested();
        KillGroup(process);
        await Task.WhenAny(exit, Task.Delay(OutputPatience, cancellationToken));
    }

    private static void Stop(Process process)
    {
        KillGroup(process);
        try
        {
            process.Kill(entireProcessTree: true);
        }
        catch (InvalidOperationException)
        {
            // It has stopped already.
        }
    }

    // The leader starts the group in its own process, so the group has the number of the process.
    private static void KillGroup(Process process)
    {
        if (GroupLeader is not null)
        {
            _ = Kill(-process.Id, KillSignal);
        }
    }

    [LibraryImport("libc", EntryPoint = "kill")]
    private static partial int Kill(int process, int signal);
}
