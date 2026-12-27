using System.ComponentModel.DataAnnotations;

namespace Api.Providers;

internal sealed class ProviderOptions
{
    public const string Section = "Providers";

    // For one call. A lookup makes two.
    [Range(10, 900)]
    public int TimeoutSeconds { get; set; } = 240;
}
