using System.Text.Json.Nodes;

namespace Api.Lookups.Answers;

// The strict subset of JSON Schema that every provider accepts: all properties required, none added. What is unknown is
// an empty text or an empty list, because unions with null count against the limits of some providers.
internal static class JsonSchema
{
    public static JsonObject Object(params (string Name, JsonObject Schema)[] properties) => new()
    {
        ["type"] = "object",
        ["properties"] = new JsonObject(properties.Select(property => KeyValuePair.Create(property.Name, (JsonNode?)property.Schema))),
        ["required"] = new JsonArray([.. properties.Select(property => JsonValue.Create(property.Name))]),
        ["additionalProperties"] = false,
    };

    public static JsonObject List(JsonObject items, string? description = null) =>
        Describe(new JsonObject { ["type"] = "array", ["items"] = items }, description);

    public static JsonObject Text(string? description = null) => Describe(new JsonObject { ["type"] = "string" }, description);

    public static JsonObject Integer(string? description = null) => Describe(new JsonObject { ["type"] = "integer" }, description);

    public static JsonObject YesNo(string? description = null) => Describe(new JsonObject { ["type"] = "boolean" }, description);

    public static JsonObject OneOf(IEnumerable<string> names, string? description = null) => Describe(
        new JsonObject { ["type"] = "string", ["enum"] = new JsonArray([.. names.Select(name => JsonValue.Create(name))]) },
        description);

    private static JsonObject Describe(JsonObject schema, string? description)
    {
        if (description is not null)
        {
            schema["description"] = description;
        }

        return schema;
    }
}
