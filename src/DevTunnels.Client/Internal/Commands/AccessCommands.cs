using DevTunnels.Client.Access;
using DevTunnels.Client.Internal.Cli;
using DevTunnels.Client.Internal.Json;
using DevTunnels.Client.Tunnels;

namespace DevTunnels.Client.Internal.Commands;

/// <summary>Who may use a tunnel or port.</summary>
internal sealed class AccessCommands(CliRunner cli)
{
    private const string GitHub = "github";

    /// <summary>Gets the rules that lead to the entries, without inherited ones and kinds the CLI cannot create.</summary>
    public static IReadOnlyList<DevTunnelAccessRule> RulesOf(
        IReadOnlyList<DevTunnelAccessEntry> entries
    ) =>
        [
            .. entries
                .Where(static entry => entry is { IsInherited: false, Expiration: null })
                .Select(ToRule)
                .OfType<DevTunnelAccessRule>(),
        ];

    public async ValueTask<IReadOnlyList<DevTunnelAccessEntry>> GetAsync(
        DevTunnelId id,
        int? port,
        CancellationToken ct
    ) => await QueryAsync(Arguments("access list", id, port), ct).ConfigureAwait(false);

    public async ValueTask<IReadOnlyList<DevTunnelAccessEntry>> AddAsync(
        DevTunnelId id,
        int? port,
        DevTunnelAccessRule rule,
        CancellationToken ct
    )
    {
        CliArguments arguments = Arguments("access create", id, port);
        _ = rule switch
        {
            AnonymousAccess => arguments.Flag("--anonymous"),
            TenantAccess => arguments.Flag("--tenant"),
            OrganizationAccess { Organization: var name } => arguments.Option("--org", name),
        };
        return await QueryAsync(
                arguments
                    .Flag("--deny", rule.Deny)
                    .Each("--scopes", ScopeNames.Of(rule.Scopes))
                    .Hours("--expiration", rule.Expiration),
                ct
            )
            .ConfigureAwait(false);
    }

    /// <summary>
    /// Makes the rules the only ones. Entries that allow go first and rules that allow come last, so nobody a new
    /// denial keeps out gets in between.
    /// </summary>
    public async ValueTask<IReadOnlyList<DevTunnelAccessEntry>> SetAsync(
        DevTunnelId id,
        int? port,
        IReadOnlyList<DevTunnelAccessRule> rules,
        CancellationToken ct
    )
    {
        IReadOnlyList<DevTunnelAccessEntry> entries = await GetAsync(id, port, ct)
            .ConfigureAwait(false);
        ILookup<bool, DevTunnelAccessEntry> obsolete = entries
            .Where(entry => !entry.IsInherited && !rules.Any(rule => Fulfills(entry, rule)))
            .ToLookup(static entry => entry.IsDeny);
        DevTunnelAccessRule[] missing =
        [
            .. rules
                .Where(rule => !entries.Any(entry => Fulfills(entry, rule)))
                .OrderByDescending(static rule => rule.Deny),
        ];

        foreach (DevTunnelAccessEntry entry in obsolete[false])
        {
            entries = await RemoveAsync(id, port, entries, entry, ct).ConfigureAwait(false);
        }

        List<DevTunnelAccessEntry> denials = [.. obsolete[true]];
        foreach (DevTunnelAccessRule rule in missing.Where(static rule => rule.Deny))
        {
            // The CLI leaves an entry as it is when only the expiration of a new one differs.
            if (denials.Find(entry => IsFor(entry, rule)) is { } renewed)
            {
                entries = await RemoveAsync(id, port, entries, renewed, ct).ConfigureAwait(false);
                _ = denials.Remove(renewed);
            }

            entries = await AddAsync(id, port, rule, ct).ConfigureAwait(false);
        }

        foreach (DevTunnelAccessEntry entry in denials)
        {
            entries = await RemoveAsync(id, port, entries, entry, ct).ConfigureAwait(false);
        }

        foreach (DevTunnelAccessRule rule in missing.Where(static rule => !rule.Deny))
        {
            entries = await AddAsync(id, port, rule, ct).ConfigureAwait(false);
        }

        return entries;
    }

    // An expiring rule starts anew, so no entry fulfills it already.
    private static bool Fulfills(DevTunnelAccessEntry entry, DevTunnelAccessRule rule) =>
        entry is { IsInherited: false, Expiration: null }
        && rule.Expiration is null
        && IsFor(entry, rule);

    private static bool IsFor(DevTunnelAccessEntry entry, DevTunnelAccessRule rule) =>
        entry.IsDeny == rule.Deny
        && entry.Scopes == rule.Scopes
        && rule switch
        {
            AnonymousAccess => entry.Type is DevTunnelAccessSubjectType.Anonymous,
            TenantAccess => entry.Type is DevTunnelAccessSubjectType.Organizations
                && entry.Provider is not GitHub,
            OrganizationAccess { Organization: var name } => entry
                is {
                    Type: DevTunnelAccessSubjectType.Organizations,
                    Provider: GitHub,
                    Subjects: [string subject]
                }
                && string.Equals(subject, name, StringComparison.OrdinalIgnoreCase),
        };

    private static bool IsSame(DevTunnelAccessEntry left, DevTunnelAccessEntry right) =>
        left with { Subjects = right.Subjects } == right
        && left.Subjects.SequenceEqual(right.Subjects, StringComparer.Ordinal);

    private static DevTunnelAccessRule? ToRule(DevTunnelAccessEntry entry)
    {
        DevTunnelAccessRule? rule = entry switch
        {
            { Type: DevTunnelAccessSubjectType.Anonymous } => new AnonymousAccess(),
            {
                Type: DevTunnelAccessSubjectType.Organizations,
                Provider: GitHub,
                Subjects: [string name]
            } => new OrganizationAccess(name),
            { Type: DevTunnelAccessSubjectType.Organizations, Provider: not GitHub } =>
                new TenantAccess(),
            _ => null,
        };
        return rule is null ? null : rule with { Deny = entry.IsDeny, Scopes = entry.Scopes };
    }

    private static CliArguments Arguments(string command, DevTunnelId id, int? port) =>
        new CliArguments(command, id).Option("--port-number", port);

    // The CLI removes by position and counts only the entries of the tunnel or port itself.
    private async Task<IReadOnlyList<DevTunnelAccessEntry>> RemoveAsync(
        DevTunnelId id,
        int? port,
        IReadOnlyList<DevTunnelAccessEntry> entries,
        DevTunnelAccessEntry entry,
        CancellationToken ct
    )
    {
        int index = entries
            .Where(static entry => !entry.IsInherited)
            .ToList()
            .FindIndex(candidate => IsSame(candidate, entry));
        return index < 0
            ? entries
            : await QueryAsync(
                    Arguments("access delete", id, port).Option("--index", index),
                    ct,
                    canRepeat: false
                )
                .ConfigureAwait(false);
    }

    private async Task<IReadOnlyList<DevTunnelAccessEntry>> QueryAsync(
        CliArguments arguments,
        CancellationToken ct,
        bool canRepeat = true
    )
    {
        AccessEnvelope answer = await cli.QueryAsync(
                arguments,
                DevTunnelsJsonContext.Default.AccessEnvelope,
                ct,
                canRepeat
            )
            .ConfigureAwait(false);
        return answer.AccessControlEntries;
    }
}
