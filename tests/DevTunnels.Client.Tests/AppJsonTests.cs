using System.Text.Json;
using System.Text.Json.Serialization;
using DevTunnels.Client.Account;

namespace DevTunnels.Client.Tests;

/// <summary>An app can put the types of the library into a JSON context of its own.</summary>
[TestClass]
public sealed partial class AppJsonTests
{
    [TestMethod]
    public void Answers_InAContextOfTheApp_AreReadAsWritten()
    {
        DevTunnelLimit limit = new()
        {
            Name = "BandwidthPerUser",
            Used = 1024,
            ResetsAt = new(2027, 1, 28, 20, 2, 0, TimeSpan.Zero),
        };
        string json = JsonSerializer.Serialize(limit, AppJsonContext.Default.DevTunnelLimit);
        Assert.AreEqual(
            limit,
            JsonSerializer.Deserialize(json, AppJsonContext.Default.DevTunnelLimit)
        );
    }

    [JsonSourceGenerationOptions(
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    )]
    [JsonSerializable(typeof(DevTunnelLimit))]
    private sealed partial class AppJsonContext : JsonSerializerContext;
}
