using System.Globalization;
using System.Text.Json.Nodes;

namespace DevTunnels.Client.Tests.Fakes;

/// <summary>Answers the management commands like the service does, from tunnels kept in memory.</summary>
internal sealed class FakeService
{
    private readonly Lock _gate = new();
    private readonly Queue<(string Command, int ExitCode, string Error)> _failures = new();

    public Dictionary<string, FakeTunnel> Tunnels { get; } = [];

    /// <summary>Lets the next call of a command fail.</summary>
    public void Fail(string command, int exitCode, string error) =>
        _failures.Enqueue((command, exitCode, error));

    public FakeTunnel Add(string name)
    {
        var tunnel = new FakeTunnel { Id = $"{name}.euw" };
        Tunnels.Add(name, tunnel);
        return tunnel;
    }

    public async Task AnswerAsync(FakeCall call)
    {
        (int exitCode, string text) = Answer(call);
        await (exitCode is 0 ? call.PrintAsync(text) : call.PrintErrorAsync(text));
        await call.ExitAsync(exitCode);
    }

    private static (int ExitCode, string Text) Success(string name, JsonNode content) =>
        (0, new JsonObject { [name] = content }.ToString());

    private static (int ExitCode, string Text) Update(FakeTunnel tunnel, FakeCall call)
    {
        tunnel.Change(call);
        return Success("tunnel", tunnel.ToJson(withExpiration: false));
    }

    private static (int ExitCode, string Text) AnswerPort(FakeTunnel tunnel, FakeCall call)
    {
        int number = int.Parse(call.Option("--port-number") ?? "0", CultureInfo.InvariantCulture);
        if (call.Arguments[1] is "create")
        {
            var created = new FakeTunnel
            {
                Id = tunnel.Id,
                Port = number,
                Protocol = call.Option("--protocol") ?? "auto",
            };
            created.Change(call);
            tunnel.Ports.Add(number, created);
            return Success("port", created.ToJson());
        }

        string missing = string.Create(
            CultureInfo.InvariantCulture,
            $"Tunnel port not found: {tunnel.Id}:{number}"
        );
        if (!tunnel.Ports.TryGetValue(number, out FakeTunnel? port))
        {
            return call.Arguments[1] is "delete" ? Success("warning", missing) : (2, missing);
        }

        switch (call.Arguments[1])
        {
            case "delete":
                _ = tunnel.Ports.Remove(number);
                return Success(
                    "deletedPort",
                    missing[(missing.IndexOf(':', StringComparison.Ordinal) + 2)..]
                );
            case "update":
                port.Change(call);
                break;
        }

        return Success("port", port.ToJson());
    }

    private static (int ExitCode, string Text) AnswerAccess(FakeTunnel tunnel, FakeCall call)
    {
        FakeTunnel owner = call.Option("--port-number") is { } number
            ? tunnel.Ports[int.Parse(number, CultureInfo.InvariantCulture)]
            : tunnel;
        switch (call.Arguments[1])
        {
            case "create":
                string? organization = call.Option("--org");
                var entry = new JsonObject
                {
                    ["type"] = organization is null ? "Anonymous" : "Organizations",
                    ["subjects"] = new JsonArray([
                        .. organization is null ? [] : new JsonNode[] { organization },
                    ]),
                    ["scopes"] = new JsonArray([
                        .. call.Options("--scopes").Select(static scope => JsonValue.Create(scope)),
                    ]),
                };
                if (organization is not null)
                {
                    entry["provider"] = "github";
                }

                if (call.Arguments.Contains("--deny"))
                {
                    entry["isDeny"] = true;
                }

                if (call.Option("--expiration") is not null)
                {
                    entry["expiration"] = "2099-12-28T21:19:41.034854Z";
                }

                owner.Access.Add(entry);
                break;
            case "delete":
                owner.Access.RemoveAt(
                    int.Parse(call.Option("--index") ?? "", CultureInfo.InvariantCulture)
                );
                break;
        }

        // A port lists what it inherits first.
        JsonArray entries = [];
        if (owner != tunnel)
        {
            foreach (JsonObject inherited in tunnel.Access)
            {
                JsonNode copy = inherited.DeepClone();
                copy["isInherited"] = true;
                entries.Add(copy);
            }
        }

        foreach (JsonObject own in owner.Access)
        {
            entries.Add(own.DeepClone());
        }

        string warning = call.Option("--org") is null
            ? ""
            : "Warning: GitHub membership checks may require an organization admin.\n\n";
        return (0, warning + new JsonObject { ["accessControlEntries"] = entries });
    }

    private (int ExitCode, string Text) Answer(FakeCall call)
    {
        lock (_gate)
        {
            if (
                _failures.TryPeek(out (string Command, int ExitCode, string Error) failure)
                && call.Command.StartsWith(failure.Command, StringComparison.Ordinal)
            )
            {
                _ = _failures.Dequeue();
                return (failure.ExitCode, failure.Error);
            }

            bool isPart = call.Arguments[0] is "port" or "access";
            string id = call.Arguments[isPart ? 2 : 1];
            string name = id.Split('.')[0];
            if (call.Arguments[0] is "create")
            {
                return Create(name, call);
            }

            if (!Tunnels.TryGetValue(name, out FakeTunnel? tunnel))
            {
                return (2, $"Tunnel not found: {id}");
            }

            return call.Arguments[0] switch
            {
                "show" => Success("tunnel", tunnel.ToJson()),
                "update" => Update(tunnel, call),
                "delete" => Delete(name, tunnel),
                "port" => AnswerPort(tunnel, call),
                "access" => AnswerAccess(tunnel, call),
                _ => (1, $"Unrecognized command or argument '{call.Arguments[0]}'."),
            };
        }
    }

    private (int ExitCode, string Text) Create(string name, FakeCall call)
    {
        if (Tunnels.ContainsKey(name))
        {
            return (
                1,
                "Tunnel service error: Conflict with existing entity. Retry tunnel operation.\nRequest ID: 1-2"
            );
        }

        FakeTunnel tunnel = Add(name);
        tunnel.Change(call);
        return Success("tunnel", tunnel.ToJson());
    }

    private (int ExitCode, string Text) Delete(string name, FakeTunnel tunnel)
    {
        _ = Tunnels.Remove(name);
        return Success("deletedTunnel", tunnel.Id);
    }
}
