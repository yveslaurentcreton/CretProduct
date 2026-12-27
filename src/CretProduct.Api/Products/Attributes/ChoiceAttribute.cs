using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Products.Attributes;

// Broader: The option that says the same with less detail, as "SSD" does for "NVMe SSD".
internal sealed record Option(string Name, string? Broader = null);

internal sealed class ChoiceAttribute : AttributeDefinition
{
    public required IReadOnlyList<Option> Choices { get; init; }

    public override AttributeForm Form => AttributeForm.Choice;

    public override IReadOnlyList<string> Options => [.. Choices.Select(choice => choice.Name)];

    public override JsonObject ValueSchema() => new()
    {
        ["type"] = "string",
        ["enum"] = new JsonArray([.. Choices.Select(choice => JsonValue.Create(choice.Name))]),
    };

    public override JsonValue? Normalize(JsonElement value, string? unit) =>
        value.ValueKind == JsonValueKind.String && Find(value.GetString()!.Trim()) is { } choice ? JsonValue.Create(choice.Name) : null;

    public override Agreement Compare(JsonValue left, JsonValue right)
    {
        var leftName = left.GetValue<string>();
        var rightName = right.GetValue<string>();
        if (leftName == rightName)
        {
            return Agreement.Same;
        }

        if (IsBroaderThan(leftName, rightName))
        {
            return Agreement.LessSpecific;
        }

        return IsBroaderThan(rightName, leftName) ? Agreement.MoreSpecific : Agreement.Different;
    }

    private bool IsBroaderThan(string broad, string name)
    {
        for (var choice = Find(name); choice?.Broader is { } broader; choice = Find(broader))
        {
            if (broader == broad)
            {
                return true;
            }
        }

        return false;
    }

    private Option? Find(string name) => Choices.FirstOrDefault(choice => choice.Name.Equals(name, StringComparison.OrdinalIgnoreCase));
}
