using System.Text.Json;

namespace LandingBuilder.Api.Mcp;

internal static class BlockPropertySchema
{
    // The catalog exporter rejects Zod constructs outside this JSON Schema subset.
    public static IEnumerable<(string Path, string Message)> Validate(JsonElement value, JsonElement schema, string path)
    {
        if (schema.TryGetProperty("anyOf", out var choices)
            && !choices.EnumerateArray().Any(choice => !Validate(value, choice, path).Any()))
            yield return (path, "Value does not match any allowed schema.");
        if (schema.TryGetProperty("const", out var constant) && !JsonElement.DeepEquals(value, constant))
            yield return (path, "Value does not match the allowed literal.");
        if (schema.TryGetProperty("enum", out var allowed)
            && !allowed.EnumerateArray().Any(item => JsonElement.DeepEquals(value, item)))
            yield return (path, "Choose one of the values in the block catalog.");

        if (!schema.TryGetProperty("type", out var type)) yield break;
        var expected = type.GetString();
        var valid = expected switch
        {
            "object" => value.ValueKind == JsonValueKind.Object,
            "array" => value.ValueKind == JsonValueKind.Array,
            "string" => value.ValueKind == JsonValueKind.String,
            "number" => value.ValueKind == JsonValueKind.Number,
            "integer" => value.ValueKind == JsonValueKind.Number && value.GetDouble() % 1 == 0,
            "boolean" => value.ValueKind is JsonValueKind.True or JsonValueKind.False,
            "null" => value.ValueKind == JsonValueKind.Null,
            _ => false
        };
        if (!valid)
        {
            yield return (path, $"Expected {expected}.");
            yield break;
        }

        switch (value.ValueKind)
        {
            case JsonValueKind.Object:
                var fields = schema.GetProperty("properties");
                foreach (var field in schema.GetProperty("required").EnumerateArray())
                    if (!value.TryGetProperty(field.GetString()!, out _))
                        yield return ($"{path}.{field.GetString()}", "Required property is missing.");
                foreach (var property in value.EnumerateObject())
                {
                    var propertyPath = $"{path}.{property.Name}";
                    if (!fields.TryGetProperty(property.Name, out var fieldSchema))
                        yield return (propertyPath, "Property is not defined in the block catalog.");
                    else
                        foreach (var issue in Validate(property.Value, fieldSchema, propertyPath)) yield return issue;
                }
                break;
            case JsonValueKind.Array:
                if (OutsideBounds(value.GetArrayLength(), schema, "minItems", "maxItems"))
                    yield return (path, "Array length is outside the allowed range.");
                var index = 0;
                foreach (var item in value.EnumerateArray())
                {
                    foreach (var issue in Validate(item, schema.GetProperty("items"), $"{path}[{index}]"))
                        yield return issue;
                    index++;
                }
                break;
            case JsonValueKind.String:
                if (OutsideBounds(value.GetString()!.Length, schema, "minLength", "maxLength"))
                    yield return (path, "String length is outside the allowed range.");
                break;
            case JsonValueKind.Number:
                var number = value.GetDouble();
                if (!double.IsFinite(number) || OutsideBounds(number, schema, "minimum", "maximum")
                    || (schema.TryGetProperty("exclusiveMinimum", out var min) && number <= min.GetDouble())
                    || (schema.TryGetProperty("exclusiveMaximum", out var max) && number >= max.GetDouble()))
                    yield return (path, "Number is outside the allowed range.");
                break;
        }
    }

    private static bool OutsideBounds(double value, JsonElement schema, string minimum, string maximum) =>
        (schema.TryGetProperty(minimum, out var min) && value < min.GetDouble())
        || (schema.TryGetProperty(maximum, out var max) && value > max.GetDouble());
}
