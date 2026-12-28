using System.Globalization;
using System.Text.Json.Nodes;

namespace DevTunnels.Client.Tests.Fakes;

/// <summary>A tunnel or port of the fake service.</summary>
internal sealed class FakeTunnel
{
    public required string Id { get; init; }

    public int? Port { get; init; }

    public string Protocol { get; init; } = "auto";

    public string? Description { get; set; }

    public List<string> Labels { get; } = [];

    public string Expiration { get; set; } = "30 days";

    public string? HostHeader { get; set; }

    public int HostConnections { get; set; }

    public List<JsonObject> Access { get; } = [];

    public SortedDictionary<int, FakeTunnel> Ports { get; } = [];

    /// <summary>Takes over what an update or creation says.</summary>
    public void Change(FakeCall call)
    {
        Description = call.Option("--description") ?? Description;
        HostHeader = call.Option("--host-header") ?? HostHeader;
        Labels.AddRange([.. call.Options("--labels"), .. call.Options("--add-labels")]);
        _ = Labels.RemoveAll(call.Options("--remove-labels").Contains);
        if (call.Option("--expiration") is { } hours)
        {
            int count = int.Parse(hours.TrimEnd('h'), CultureInfo.InvariantCulture);
            Expiration =
                count % 24 is 0 && count > 24
                    ? string.Create(CultureInfo.InvariantCulture, $"{count / 24} days")
                    : string.Create(CultureInfo.InvariantCulture, $"{count} hours");
        }
    }

    public JsonObject ToJson(bool withExpiration = true)
    {
        var json = new JsonObject
        {
            ["tunnelId"] = Id,
            ["labels"] = new JsonArray([.. Labels.Select(static label => JsonValue.Create(label))]),
            ["accessControl"] = AccessJson(),
            ["clientConnections"] = 0,
        };
        if (Description is not null)
        {
            json["description"] = Description;
        }

        if (HostHeader is not null)
        {
            json["hostRequestHeader"] = HostHeader;
        }

        if (Port is { } number)
        {
            json["portNumber"] = number;
            json["protocol"] = Protocol;
            return json;
        }

        json["hostConnections"] = HostConnections;
        json["ports"] = new JsonArray([.. Ports.Values.Select(SummarizePort)]);
        if (withExpiration)
        {
            json["tunnelExpiration"] = Expiration;
            json["currentUploadRate"] = "0 MB/s (limit: 20 MB/s)";
        }

        return json;
    }

    public JsonArray AccessJson() => [.. Access.Select(static entry => entry.DeepClone())];

    private JsonObject SummarizePort(FakeTunnel port)
    {
        var json = new JsonObject { ["portNumber"] = port.Port, ["protocol"] = port.Protocol };
        if (HostConnections > 0)
        {
            json["portUri"] = string.Create(
                CultureInfo.InvariantCulture,
                $"https://abc-{port.Port}.euw.devtunnels.ms/"
            );
        }

        return json;
    }
}
