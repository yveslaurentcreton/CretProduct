using Api.Providers.Codex;
using Api.Tests.Support;
using Microsoft.Extensions.Hosting.Internal;
using Microsoft.Extensions.Logging.Abstractions;

namespace Api.Tests.Providers;

public sealed class CodexLoginTests : IDisposable
{
    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("codex-");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public async Task StartAsync_CodeConfirmed_IsSignedIn()
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        using var login = CreateLogin($"""
            cd {_directory.FullName}
            if [ "$2" = "status" ]; then test -f confirmed; exit $?; fi
            printf '1. Open this link\n   \033[94mhttps://sign-in.example/device\033[0m\n'
            printf '2. Enter this one-time code \033[90m(expires in 15 minutes)\033[0m\n   \033[94mABCD-12345\033[0m\n'
            while [ ! -f confirmed ]; do sleep 0.02; done
            """);
        var before = await login.ReadAsync(Cancellation);

        // Act
        var started = await login.StartAsync(Cancellation);
        var repeated = await login.StartAsync(Cancellation);
        await File.WriteAllTextAsync(Path.Combine(_directory.FullName, "confirmed"), "", Cancellation);
        var after = await WaitUntilDoneAsync(login);

        // Assert
        Assert.Equal(CodexLoginState.SignedOut, before.State);
        Assert.Equal(new CodexLoginStatus(CodexLoginState.Waiting, "https://sign-in.example/device", "ABCD-12345"), started);
        Assert.Equal(started, repeated);
        Assert.Equal(new CodexLoginStatus(CodexLoginState.SignedIn), after);
    }

    [Fact]
    public async Task StartAsync_CodexRefuses_SaysWhy()
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        using var login = CreateLogin("""
            [ "$2" = "status" ] && exit 1
            echo 'Error logging in: sign-in with a code is turned off' >&2
            exit 1
            """);

        // Act
        var status = await login.StartAsync(Cancellation);

        // Assert
        Assert.Equal(new CodexLoginStatus(CodexLoginState.SignedOut, Error: "Error logging in: sign-in with a code is turned off"), status);
    }

    private static async Task<CodexLoginStatus> WaitUntilDoneAsync(CodexLogin login)
    {
        var status = await login.ReadAsync(Cancellation);
        while (status.State == CodexLoginState.Waiting)
        {
            await Task.Delay(20, Cancellation);
            status = await login.ReadAsync(Cancellation);
        }

        return status;
    }

    private CodexLogin CreateLogin(string script) =>
        new(FakeCodex.Create(_directory, script), new ApplicationLifetime(NullLogger<ApplicationLifetime>.Instance), NullLogger<CodexLogin>.Instance);
}
