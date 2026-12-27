using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Products.Attributes;

internal abstract class AttributeDefinition
{
    public required string Key { get; init; }

    public required string Label { get; init; }

    public required string Group { get; init; }

    // Tells a provider what exactly to report.
    public required string Guidance { get; init; }

    public abstract AttributeForm Form { get; }

    public virtual string? Unit => null;

    public virtual IReadOnlyList<string> AcceptedUnits => [];

    public virtual IReadOnlyList<string> Options => [];

    public abstract JsonObject ValueSchema();

    // The value in its one form, or null when it is not a value of this attribute.
    public abstract JsonValue? Normalize(JsonElement value, string? unit);

    public abstract Agreement Compare(JsonValue left, JsonValue right);
}
