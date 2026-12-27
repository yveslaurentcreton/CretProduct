using System.ComponentModel.DataAnnotations;

namespace Api.Data;

internal sealed class DataOptions
{
    public const string Section = "Data";

    // Holds the database, the key ring and the images.
    [Required]
    public string Directory { get; set; } = "data";

    public string DatabaseFile => Path.Combine(FullPath, "lookups.db");

    public string KeyDirectory => Path.Combine(FullPath, "keys");

    public string ImageDirectory => Path.Combine(FullPath, "images");

    private string FullPath => Path.GetFullPath(Directory);
}
