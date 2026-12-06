using System.Text.Json;

using EveIncomeCockpit.Infrastructure.Assets;
using EveIncomeCockpit.Infrastructure.Sync;

namespace EveIncomeCockpit.Infrastructure.Corporation;

/// <summary>
/// Reads the corporation responses: a character's corporation and roles, the corporation's name, its division names
/// and wallet balances. Anything malformed rejects the whole response.
/// </summary>
public static class EsiCorporationJson
{
    public static long ParseCorporationId(string body)
    {
        var id = Parse<CharacterDto>(body, "character").CorporationId;

        return id > 0 ? id : throw new SyncImportException("ESI character without corporation.");
    }

    public static string ParseName(string body)
    {
        var name = Parse<NamedDto>(body, "corporation").Name;

        return string.IsNullOrWhiteSpace(name) ? throw new SyncImportException("ESI corporation without name.") : name;
    }

    public static IReadOnlyList<string> ParseRoles(string body)
    {
        return Parse<RolesDto>(body, "roles").Roles ?? [];
    }

    public static IReadOnlyDictionary<int, string?> ParseWalletDivisionNames(string body)
    {
        var divisions = Parse<DivisionsDto>(body, "divisions").Wallet ?? [];

        return divisions.Where(division => IsDivision(division.Division))
            .ToDictionary(division => division.Division, division => string.IsNullOrWhiteSpace(division.Name) ? null : division.Name);
    }

    public static IReadOnlyDictionary<int, decimal> ParseBalances(string body)
    {
        var balances = EsiAssetJson.ParseList<BalanceDto>(body, "corporation wallets");

        return balances.All(balance => IsDivision(balance.Division))
            ? balances.ToDictionary(balance => balance.Division, balance => balance.Balance)
            : throw new SyncImportException("ESI corporation wallet with an unknown division.");
    }

    private static bool IsDivision(int division)
    {
        return division is >= 1 and <= 7;
    }

    private static T Parse<T>(string body, string what)
        where T : class
    {
        try
        {
            return JsonSerializer.Deserialize<T>(body, EsiAssetJson.Options) ?? throw new SyncImportException($"ESI {what} is empty.");
        }
        catch (JsonException error)
        {
            throw new SyncImportException($"ESI {what} is not valid data.", error);
        }
    }

    private sealed record CharacterDto(long CorporationId);

    private sealed record NamedDto(string? Name);

    private sealed record RolesDto(List<string>? Roles);

    private sealed record DivisionsDto(List<DivisionDto>? Wallet);

    private sealed record DivisionDto(int Division, string? Name);

    private sealed record BalanceDto(int Division, decimal Balance);
}
