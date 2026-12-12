using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Disconnects a character: the local credentials go first, so a failed call to CCP never keeps them, then the
/// refresh token is revoked at EVE SSO. The history and modules stay for a later reconnect.
/// </summary>
public sealed class CharacterSignOut(CharacterStore characters, TokenClient tokens)
{
    /// <returns>False when CCP could not be told; the user can still revoke the app on CCP's support site.</returns>
    public async Task<bool> DisconnectAsync(string characterId, CancellationToken cancellationToken)
    {
        var refreshToken = StoredRefreshToken(characterId);
        characters.Disconnect(characterId);

        if (refreshToken is null)
        {
            return true;
        }

        try
        {
            await tokens.RevokeAsync(refreshToken, cancellationToken).ConfigureAwait(false);
            return true;
        }
        catch (Exception error) when (error is HttpRequestException or SsoException or TaskCanceledException)
        {
            return false;
        }
    }

    /// <summary>Disconnects every connected character; false when any revoke did not reach CCP.</summary>
    public async Task<bool> DisconnectAllAsync(CancellationToken cancellationToken)
    {
        var allRevoked = true;

        foreach (var character in characters.List().Where(character => character.IsConnected))
        {
            allRevoked &= await DisconnectAsync(character.CharacterId, cancellationToken).ConfigureAwait(false);
        }

        return allRevoked;
    }

    // A token this machine cannot decrypt cannot be revoked either; disconnecting still removes it.
    private string? StoredRefreshToken(string characterId)
    {
        try
        {
            return characters.LoadTokens(characterId)?.RefreshToken;
        }
        catch (SsoException)
        {
            return null;
        }
    }
}
