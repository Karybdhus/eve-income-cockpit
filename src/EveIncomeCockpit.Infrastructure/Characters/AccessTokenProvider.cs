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

        // Keys first: a refresh can hand out a new refresh token, which an outage at the key endpoint would lose.
        var keys = await SigningKeysAsync(cancellationToken).ConfigureAwait(false);
        var refreshed = await tokens.RefreshAsync(stored.RefreshToken, cancellationToken).ConfigureAwait(false);
        var identity = validator.Validate(refreshed.AccessToken, keys);

        EnsureSameCharacterAndOwner(characterId, identity);
        characters.SaveAuthorization(identity, refreshed);

        return refreshed.AccessToken;
    }

    // The keys come from CCP over the network too; an outage there is no reason to log in again.
    private async Task<SigningKeys> SigningKeysAsync(CancellationToken cancellationToken)
    {
        try
        {
            return await loadSigningKeys(cancellationToken).ConfigureAwait(false);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new SsoException("EVE SSO signing keys did not arrive in time.", isTransient: true);
        }
        catch (HttpRequestException)
        {
            throw new SsoException("EVE SSO signing keys could not be loaded.", isTransient: true);
        }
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
