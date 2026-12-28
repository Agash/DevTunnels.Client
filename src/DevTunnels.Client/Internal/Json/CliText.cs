using System.Globalization;
using System.Text.RegularExpressions;

namespace DevTunnels.Client.Internal.Json;

/// <summary>Reads the values the CLI writes for people, such as <c>26.3 days</c> and <c>5.0 GB</c>.</summary>
internal static partial class CliText
{
    [GeneratedRegex(
        @"(?<value>\d+(?:[.,]\d+)?)\s*(?<unit>[a-z]+)",
        RegexOptions.IgnoreCase | RegexOptions.CultureInvariant,
        matchTimeoutMilliseconds: 1000
    )]
    private static partial Regex Quantity { get; }

    /// <summary>Reads a duration of one or more parts.</summary>
    public static TimeSpan? ReadDuration(string? text)
    {
        TimeSpan total = TimeSpan.Zero;
        bool found = false;
        foreach (Match match in Quantity.Matches(text ?? ""))
        {
            double value = ReadNumber(match);
            TimeSpan? part = char.ToLowerInvariant(match.Groups["unit"].Value[0]) switch
            {
                'd' => TimeSpan.FromDays(value),
                'h' => TimeSpan.FromHours(value),
                'm' => TimeSpan.FromMinutes(value),
                's' => TimeSpan.FromSeconds(value),
                _ => null,
            };
            if (part is null)
            {
                return null;
            }

            total += part.Value;
            found = true;
        }

        return found ? total : null;
    }

    /// <summary>Reads every amount of data in a text, with 1024 bytes to the kilobyte.</summary>
    public static IReadOnlyList<long> ReadByteSizes(string? text)
    {
        var sizes = new List<long>();
        foreach (Match match in Quantity.Matches(text ?? ""))
        {
            double? unit = match.Groups["unit"].Value.ToUpperInvariant() switch
            {
                "B" or "BYTE" or "BYTES" => 1,
                "KB" => 1L << 10,
                "MB" => 1L << 20,
                "GB" => 1L << 30,
                "TB" => 1L << 40,
                _ => null,
            };
            if (unit is not null)
            {
                sizes.Add((long)(ReadNumber(match) * unit.Value));
            }
        }

        return sizes;
    }

    private static double ReadNumber(Match match) =>
        double.Parse(
            match.Groups["value"].ValueSpan.ToString().Replace(',', '.'),
            CultureInfo.InvariantCulture
        );
}
