using System.Text.Json;
using System.Text.Json.Nodes;

namespace Api.Products.Attributes;

internal sealed class YesNoAttribute : AttributeDefinition
{
    public override AttributeForm Form => AttributeForm.YesNo;

    public override JsonObject ValueSchema() => new() { ["type"] = "boolean" };

    public override JsonValue? Normalize(JsonElement value, string? unit) =>
        value.ValueKind is JsonValueKind.True or JsonValueKind.False ? JsonValue.Create(value.GetBoolean()) : null;

    public override Agreement Compare(JsonValue left, JsonValue right) =>
        left.GetValue<bool>() == right.GetValue<bool>() ? Agreement.Same : Agreement.Different;
}
