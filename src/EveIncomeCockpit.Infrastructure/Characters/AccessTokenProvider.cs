using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Hands out a valid access token for ESI calls, refreshing it shortly before expiry.
/// A refreshed token must belong to the same character and owner; a verified scope loss is accepted.
/// </summary>
public sealed class AccessTokenProvider(
    TokenClient tokens,
    Func<CancellationToken, Task<SigningKeys>> loadSigningKeys,
    AccessTokenValidator validator,
    CharacterStore characters,
    TimeProvider timeProvider)
{
    private static readonly TimeSpan RefreshMargin = TimeSpan.FromSeconds(60);

    public async Task<string> AccessTokenAsync(string characterId, CancellationToken cancellationToken)
    {
        var stored = characters.LoadTokens(characterId)
            ?? throw new SsoException("Character is not connected.");

        if (stored.ExpiresAt - RefreshMargin > timeProvider.GetUtcNow())
        {
            return stored.AccessToken;
        }

        var refreshed = await tokens.RefreshAsync(stored.RefreshToken, cancellationToken).ConfigureAwait(false);
        var keys = await loadSigningKeys(cancellationToken).ConfigureAwait(false);
        var identity = validator.Validate(refreshed.AccessToken, keys);

        EnsureSameCharacterAndOwner(characterId, identity);
        characters.SaveAuthorization(identity, refreshed);

        return refreshed.AccessToken;
    }

    private void EnsureSameCharacterAndOwner(string characterId, CharacterIdentity identity)
    {
        var known = characters.Find(characterId);

        if (identity.CharacterId != characterId || known is null || known.OwnerHash != identity.OwnerHash)
        {
            characters.Disconnect(characterId);
            throw new SsoException("Refreshed token belongs to another character or owner. Please reconnect.");
        }
    }
}
