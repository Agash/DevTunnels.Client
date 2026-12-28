using System.Globalization;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Cli;

/// <summary>Builds the arguments of one command.</summary>
/// <param name="command">The command, such as <c>port create</c>. It is all an error message names, as arguments can hold secrets.</param>
internal sealed class CliArguments(string command)
{
    private readonly List<string> _values = [.. command.Split(' ')];

    public CliArguments(string command, DevTunnelId tunnel)
        : this(command) => _values.Add(tunnel.ToString());

    public string Command { get; } = command;

    public IReadOnlyList<string> Values => _values;

    /// <summary>Adds an option with its value, unless the value is null.</summary>
    public CliArguments Option(string name, string? value)
    {
        if (value is not null)
        {
            _values.Add(name);
            _values.Add(value);
        }

        return this;
    }

    /// <summary>Adds an option with its value, unless the value is null.</summary>
    public CliArguments Option(string name, int? value) =>
        Option(name, value?.ToString(CultureInfo.InvariantCulture));

    /// <summary>Adds a time in whole hours, unless it is null.</summary>
    public CliArguments Hours(string name, TimeSpan? value) =>
        Option(
            name,
            value is { } time
                ? string.Create(
                    CultureInfo.InvariantCulture,
                    $"{(int)Math.Ceiling(time.TotalHours)}h"
                )
                : null
        );

    /// <summary>Adds a time in whole seconds, unless it is null.</summary>
    public CliArguments Seconds(string name, TimeSpan? value) =>
        Option(name, value is { } time ? (int)Math.Ceiling(time.TotalSeconds) : null);

    /// <summary>Repeats an option for each value, which is how the CLI takes lists.</summary>
    public CliArguments Each(string name, IEnumerable<string> values)
    {
        foreach (string value in values)
        {
            _ = Option(name, value);
        }

        return this;
    }

    public CliArguments Flag(string name, bool isSet = true)
    {
        if (isSet)
        {
            _values.Add(name);
        }

        return this;
    }
}
