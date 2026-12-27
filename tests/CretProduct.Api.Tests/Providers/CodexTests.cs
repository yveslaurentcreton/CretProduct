using System.Diagnostics;
using System.Text.Json.Nodes;
using Api.Providers;
using Api.Providers.Codex;
using Api.Tests.Support;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace Api.Tests.Providers;

public sealed class CodexTests : IDisposable
{
    private const string AnswerFile = """
        cat > /dev/null
        while [ "$1" != "--output-last-message" ]; do shift; done

        """;

    private static readonly ProviderConnection Connection = new(Address: null, "codex-test", ProviderEffort.Low, Key: null);
    private static readonly ProviderTask Question = new("test", "Search the web.", "Who?", new JsonObject { ["type"] = "object" }, Country: null);

    private readonly DirectoryInfo _directory = Directory.CreateTempSubdirectory("codex-");

    private static CancellationToken Cancellation => TestContext.Current.CancellationToken;

    public void Dispose() => _directory.Delete(recursive: true);

    [Fact]
    public async Task AskAsync_RunWithASearch_ReturnsAnswerPagesAndUsage()
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        var client = CreateClient(AnswerFile + """
            echo '{"type":"item.completed","item":{"type":"web_search","action":{"type":"search"},"results":[{"url":"https://contoso.example/a"}]}}'
            echo '{"type":"item.completed","item":{"type":"web_search","action":{"type":"open_page","url":"https://contoso.example/b"}}}'
            echo '{"type":"turn.completed","usage":{"input_tokens":100,"output_tokens":20}}'
            echo '{"name":"Contoso"}' > "$2"
            """);

        // Act
        var answer = await client.AskAsync(Connection, Question, new Progress<int>(), Cancellation);

        // Assert
        Assert.Equal("""{"name":"Contoso"}""", answer.Json.Trim());
        Assert.Equal(["https://contoso.example/a", "https://contoso.example/b"], answer.VisitedPages);
        Assert.Equal(new ProviderUsage(100, 20, 1), answer.Usage);
    }

    [Fact]
    public async Task AskAsync_WithPictures_AttachesThemInsteadOfSearching()
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        var client = CreateClient("""
            cat > /dev/null
            for argument in "$@"; do
                case "$argument" in --image=*) asked="$asked $argument" ;; esac
                [ "$previous" = "--web-search" ] && asked="$argument$asked"
                [ "$previous" = "--output-last-message" ] && answer="$argument"
                previous="$argument"
            done
            echo "$asked" > "$answer"
            """);

        // Act
        var answer = await client.AskAsync(Connection, Question with { Pictures = ["/data/a.png", "/data/b.jpg"] }, new Progress<int>(), Cancellation);

        // Assert
        Assert.Equal("disabled --image=/data/a.png --image=/data/b.jpg", answer.Json.Trim());
    }

    [Theory]
    [InlineData(false, "low")]
    [InlineData(true, "low fast")]
    public async Task AskAsync_FastProvider_AsksForTheFasterService(bool isFast, string expected)
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        var client = CreateClient("""
            cat > /dev/null
            for argument in "$@"; do
                [ "$previous" = "--effort" ] && asked="$argument"
                [ "$previous" = "--service-tier" ] && asked="$asked $argument"
                [ "$previous" = "--output-last-message" ] && answer="$argument"
                previous="$argument"
            done
            echo '{"type":"item.completed","item":{"type":"web_search","action":{"type":"search"}}}'
            echo "$asked" > "$answer"
            """);

        // Act
        var answer = await client.AskAsync(Connection with { IsFast = isFast }, Question, new Progress<int>(), Cancellation);

        // Assert
        Assert.Equal(expected, answer.Json.Trim());
    }

    [Theory]
    [InlineData("echo 'unexpected status 401 Unauthorized' >&2; exit 1", "Codex is not signed in, or its login has expired. Sign in under Providers.")]
    [InlineData("""echo '{"type":"turn.failed","error":{"message":"You have hit your usage limit."}}'; exit 1""", "The usage limit of the subscription is reached.")]
    [InlineData("exit 3", "Codex stopped with code 3.")]
    [InlineData(AnswerFile + "echo '{}' > \"$2\"", "Codex answered without searching the web.")]
    public async Task AskAsync_FailedRun_SaysWhy(string script, string expected)
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        var client = CreateClient(script);

        // Act
        var exception = await Assert.ThrowsAsync<ProviderException>(() => client.AskAsync(Connection, Question, new Progress<int>(), Cancellation));

        // Assert
        Assert.Equal(expected, exception.Message);
    }

    [Fact]
    public async Task AskAsync_Cancelled_StopsWhatTheRunLeftBehind()
    {
        // Arrange
        FakeCodex.SkipOutsideLinux();
        var childFile = Path.Combine(_directory.FullName, "child");
        var client = CreateClient($"""
            sleep 300 &
            echo $! > {childFile}.tmp && mv {childFile}.tmp {childFile}
            wait
            """);
        using var source = CancellationTokenSource.CreateLinkedTokenSource(Cancellation);

        // Act
        var run = client.AskAsync(Connection, Question, new Progress<int>(), source.Token);
        while (!File.Exists(childFile))
        {
            await Task.Delay(20, Cancellation);
        }

        await source.CancelAsync();

        // Assert
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => run);
        var child = int.Parse(await File.ReadAllTextAsync(childFile, Cancellation), System.Globalization.CultureInfo.InvariantCulture);
        Assert.True(await IsGoneAsync(child));
    }

    [Fact]
    public async Task AskAsync_TurnedOff_IsRefused()
    {
        // Arrange
        var client = new CodexClient(Options.Create(new CodexOptions()), NullLogger<CodexClient>.Instance);

        // Act
        var exception = await Assert.ThrowsAsync<ProviderException>(() => client.AskAsync(Connection, Question, new Progress<int>(), Cancellation));

        // Assert
        Assert.Equal("Codex is turned off in the settings of this service.", exception.Message);
    }

    private static void SkipOutsideLinux() => Assert.SkipUnless(OperatingSystem.IsLinux(), "The stand-in for Codex is a shell script.");

    private CodexClient CreateClient(string script) => new(FakeCodex.Create(_directory, script), NullLogger<CodexClient>.Instance);

    private static async Task<bool> IsGoneAsync(int processId)
    {
        for (var attempt = 0; attempt < 100; attempt++)
        {
            try
            {
                using var process = Process.GetProcessById(processId);
                if (process.HasExited)
                {
                    return true;
                }
            }
            catch (ArgumentException)
            {
                return true;
            }

            await Task.Delay(20, Cancellation);
        }

        return false;
    }
}
