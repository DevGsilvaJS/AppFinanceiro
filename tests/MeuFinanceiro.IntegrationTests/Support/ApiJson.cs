using System.Text.Json;
using System.Text.Json.Serialization;

namespace MeuFinanceiro.IntegrationTests.Support;

internal static class ApiJson
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);

    static ApiJson()
    {
        Options.Converters.Add(new JsonStringEnumConverter(allowIntegerValues: false));
    }
}
