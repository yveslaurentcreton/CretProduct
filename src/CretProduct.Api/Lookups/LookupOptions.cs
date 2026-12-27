using System.ComponentModel.DataAnnotations;

namespace Api.Lookups;

internal sealed class LookupOptions
{
    public const string Section = "Lookups";

    // Lookups that call a provider, in any period of 24 hours.
    [Range(0, 10_000)]
    public int MaximumPerDay { get; set; } = 50;

    [Range(1, 10)]
    public int MaximumAtOnce { get; set; } = 2;

    // Two letters, such as BE. Tells the provider which country version of a product is meant.
    [RegularExpression("^[A-Z]{2}$")]
    public string? Country { get; set; }
}
