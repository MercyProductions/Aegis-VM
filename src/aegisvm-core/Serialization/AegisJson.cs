using System.Text.Json;
using System.Text.Json.Serialization;

namespace AegisVM.Core.Serialization;

public static class AegisJson
{
    public static readonly JsonSerializerOptions Options = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
        Converters = { new JsonStringEnumConverter(JsonNamingPolicy.CamelCase) }
    };
}

