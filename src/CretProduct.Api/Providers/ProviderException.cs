namespace Api.Providers;

// The message is shown to the user: it says what went wrong and never holds a key.
internal sealed class ProviderException(string message, Exception? innerException = null) : Exception(message, innerException)
{
    // What a failed call used is billed all the same.
    public ProviderUsage Usage { get; init; } = ProviderUsage.None;
}
