using System.Text.Json.Nodes;
using Api.Lookups.Evidence;
using Api.Providers;

namespace Api.Lookups.Documents;

internal enum LookupStatus
{
    Queued,
    Running,
    Found,
    Uncertain,
    NotFound,
    Failed,
}

// The one form in which every lookup is answered, whatever its outcome.
internal sealed record LookupDocument
{
    public required Guid Id { get; init; }

    public required LookupStatus Status { get; init; }

    public required string Query { get; init; }

    public required bool FromStorage { get; init; }

    public required ProgressEntry? Progress { get; init; }

    public required IReadOnlyList<Doubt> Doubts { get; init; }

    public required string? Error { get; init; }

    public required ProductSection? Product { get; init; }

    // What the question may mean when it fits several versions. Product is the best guess among them.
    public required IReadOnlyList<VersionSection> Versions { get; init; }

    public required IReadOnlyList<AttributeSection> Attributes { get; init; }

    public required IReadOnlyList<ImageSection> Images { get; init; }

    public required IReadOnlyList<SourceSection> Sources { get; init; }

    public required RunSection? Run { get; init; }
}

internal sealed record ProductSection
{
    public required Guid Id { get; init; }

    public required string Type { get; init; }

    public required string Name { get; init; }

    public required string Brand { get; init; }

    public required string Model { get; init; }

    public required string? Mpn { get; init; }

    public required IReadOnlyList<string> Eans { get; init; }
}

// Name: what sets it apart from the other versions. Query: the question that leads to exactly this version. ProductId:
// set when that version is stored already.
internal sealed record VersionSection
{
    public required string Name { get; init; }

    public required string? Mpn { get; init; }

    public required string? Ean { get; init; }

    public required string Query { get; init; }

    public required Guid? ProductId { get; init; }
}

internal sealed record AttributeSection
{
    public required string Key { get; init; }

    public required JsonNode? Value { get; init; }

    public required string? Unit { get; init; }

    public required Certainty? Certainty { get; init; }

    public required IReadOnlyList<int> Sources { get; init; }

    public required IReadOnlyList<DeviationSection> Deviations { get; init; }
}

internal sealed record DeviationSection(JsonNode Value, IReadOnlyList<int> Sources);

// The first one is the picture of the product; the others are there to choose from.
internal sealed record ImageSection
{
    public required string Url { get; init; }

    public required int Width { get; init; }

    public required int Height { get; init; }

    // Null for a picture that someone added.
    public required int? Source { get; init; }

    // What is visible on a cover: how it shows the box, whether that is this version, and why. Null for other pictures.
    public required PictureView? View { get; init; }

    public required VersionMatch? Version { get; init; }

    public required string? Seen { get; init; }

    public required bool Chosen { get; init; }
}

internal sealed record SourceSection(int Id, string Url, string Title, PageKind Kind, CodeCheck Code);

internal sealed record RunSection(string Provider, string Model, DateTimeOffset FinishedAt, long DurationMs, ProviderUsage Usage);
