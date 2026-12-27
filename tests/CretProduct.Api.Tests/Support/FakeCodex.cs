using Api.Providers.Codex;
using Microsoft.Extensions.Options;

namespace Api.Tests.Support;

// A shell script in the place of Codex, so the process handling is the real one. The container is Linux.
internal static class FakeCodex
{
    public static void SkipOutsideLinux() => Assert.SkipUnless(OperatingSystem.IsLinux(), "The stand-in for Codex is a shell script.");

    public static IOptions<CodexOptions> Create(DirectoryInfo directory, string script)
    {
        var executable = Path.Combine(directory.FullName, "codex");
        File.WriteAllText(executable, $"#!/bin/sh\n{script}\n");
        if (!OperatingSystem.IsWindows())
        {
            File.SetUnixFileMode(executable, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
        }

        return Options.Create(new CodexOptions { Enabled = true, Executable = executable });
    }
}
