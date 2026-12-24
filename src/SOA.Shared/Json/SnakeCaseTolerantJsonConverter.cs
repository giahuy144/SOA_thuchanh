using System.Text.Json;
using System.Text.Json.Serialization;

namespace SOA.Shared.Json;

/// <summary>
/// Đề bài dùng tham số snake_case (product_id, unit_price, customer_email, total_sold...),
/// trong khi các service bài 3-5 dùng camelCase. Helper này chuẩn hoá khoá JSON về
/// camelCase khi đọc, còn phản hồi vẫn giữ camelCase nhất quán.
/// </summary>
public static class SnakeCaseJson
{
    private static readonly JsonSerializerOptions WebOptions = new(JsonSerializerDefaults.Web);

    public static JsonElement Normalize(JsonElement element)
    {
        using var buffer = new MemoryStream();
        using (var writer = new Utf8JsonWriter(buffer))
        {
            WriteNormalized(writer, element);
        }
        buffer.Position = 0;
        using var doc = JsonDocument.Parse(buffer);
        return doc.RootElement.Clone();
    }

    public static T? Deserialize<T>(JsonElement element) =>
        JsonSerializer.Deserialize<T>(Normalize(element), WebOptions);

    private static void WriteNormalized(Utf8JsonWriter writer, JsonElement element)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                writer.WriteStartObject();
                foreach (var property in element.EnumerateObject())
                {
                    writer.WritePropertyName(ToCamelCase(property.Name));
                    WriteNormalized(writer, property.Value);
                }
                writer.WriteEndObject();
                break;

            case JsonValueKind.Array:
                writer.WriteStartArray();
                foreach (var item in element.EnumerateArray())
                    WriteNormalized(writer, item);
                writer.WriteEndArray();
                break;

            default:
                element.WriteTo(writer);
                break;
        }
    }

    private static string ToCamelCase(string name)
    {
        if (name.IndexOf('_') < 0) return name;
        var span = name.AsSpan();
        var sb = new System.Text.StringBuilder(name.Length);
        var upperNext = false;
        foreach (var ch in span)
        {
            if (ch == '_') { upperNext = true; continue; }
            sb.Append(upperNext ? char.ToUpperInvariant(ch) : ch);
            upperNext = false;
        }
        return sb.ToString();
    }
}

/// <summary>
/// Đăng ký vào MVC JsonOptions để mọi request DTO tự động chấp nhận cả hai kiểu gõ tên.
/// </summary>
public sealed class SnakeCaseTolerantJsonConverterFactory : JsonConverterFactory
{
    public override bool CanConvert(Type typeToConvert) =>
        typeToConvert.IsClass
        && typeToConvert != typeof(string)
        && !typeof(System.Collections.IEnumerable).IsAssignableFrom(typeToConvert)
        && typeToConvert != typeof(JsonElement)
        && typeToConvert != typeof(JsonDocument);

    public override JsonConverter CreateConverter(Type typeToConvert, JsonSerializerOptions options)
    {
        var cleanOptions = new JsonSerializerOptions(options);
        for (var i = cleanOptions.Converters.Count - 1; i >= 0; i--)
            if (cleanOptions.Converters[i] is SnakeCaseTolerantJsonConverterFactory)
                cleanOptions.Converters.RemoveAt(i);

        var converterType = typeof(SnakeCaseTolerantConverter<>).MakeGenericType(typeToConvert);
        return (JsonConverter)Activator.CreateInstance(converterType, cleanOptions)!;
    }

    private sealed class SnakeCaseTolerantConverter<T>(JsonSerializerOptions cleanOptions) : JsonConverter<T>
    {
        public override T? Read(ref Utf8JsonReader reader, Type typeToConvert, JsonSerializerOptions options)
        {
            if (reader.TokenType == JsonTokenType.Null) return default;
            using var doc = JsonDocument.ParseValue(ref reader);
            return JsonSerializer.Deserialize<T>(SnakeCaseJson.Normalize(doc.RootElement), cleanOptions);
        }

        public override void Write(Utf8JsonWriter writer, T value, JsonSerializerOptions options) =>
            JsonSerializer.Serialize(writer, value, cleanOptions);
    }
}
