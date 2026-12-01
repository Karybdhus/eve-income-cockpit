using System.Security.Cryptography;

using EveIncomeCockpit.Core.Authorization;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Runs one EVE login in the user's browser and stores the verified result.
/// Two entry points only: connect a character (identity) or grant the scopes of its selected modules.
/// </summary>
public sealed class CharacterLogin(CharacterLoginServices services)
{
    public async Task<CharacterRecord> ConnectAsync(CancellationToken cancellationToken)
    {
        var consent = ConsentRequest.IdentityOnly();
        var (identity, tokens) = await AuthorizeAsync(consent, cancellationToken).ConfigureAwait(false);
        SaveConnection(identity, tokens);

        return services.Characters.Find(identity.CharacterId)!;
    }

    /// <summary>
    /// One login that grants exactly the scopes of the character's selected modules.
    /// Selecting modules is local and needs no login; only this step talks to CCP.
    /// </summary>
    public async Task<CharacterRecord> GrantSelectedModulesAsync(string characterId, CancellationToken cancellationToken)
    {
        var existing = services.Characters.Find(characterId)
            ?? throw new SsoException("Character is not known. Connect it first.");
        var consent = ConsentRequest.ForSelectedModules(existing.EnabledModules, characterId);
        var (identity, tokens) = await AuthorizeAsync(consent, cancellationToken).ConfigureAwait(false);

        EnsureBoundCharacter(consent, identity);
        EnsureAllGranted(consent, identity);
        services.Characters.SaveAuthorization(identity, tokens);

        return services.Characters.Find(characterId)!;
    }

    private async Task<(CharacterIdentity Identity, TokenSet Tokens)> AuthorizeAsync(
        ConsentRequest consent,
        CancellationToken cancellationToken)
    {
        var pkce = PkcePair.Create();
        var state = Convert.ToHexString(RandomNumberGenerator.GetBytes(32));
        var waitingForCode = services.CodeSource.WaitForCodeAsync(state, cancellationToken);

        services.OpenBrowser(AuthorizationUrl.Build(services.Options, consent, state, pkce.Challenge));

        var code = await waitingForCode.ConfigureAwait(false);
        var tokens = await services.Tokens.ExchangeCodeAsync(code, pkce.Verifier, cancellationToken).ConfigureAwait(false);
        var keys = await services.LoadSigningKeys(cancellationToken).ConfigureAwait(false);

        return (services.Validator.Validate(tokens.AccessToken, keys), tokens);
    }

    /// <summary>
    /// An identity-only login must not narrow an existing connection: if the character already holds
    /// more scopes, its stored tokens stay and only the name is refreshed.
    /// </summary>
    private void SaveConnection(CharacterIdentity identity, TokenSet tokens)
    {
        var existing = services.Characters.Find(identity.CharacterId);
        var wouldNarrow = existing is { IsConnected: true }
            && existing.OwnerHash == identity.OwnerHash
            && existing.GrantedScopes.Except(identity.GrantedScopes).Any();

        if (wouldNarrow)
        {
            services.Characters.UpdateName(identity.CharacterId, identity.Name);
            return;
        }

        services.Characters.SaveAuthorization(identity, tokens);
    }

    private static void EnsureBoundCharacter(ConsentRequest consent, CharacterIdentity identity)
    {
        if (identity.CharacterId != consent.BoundCharacterId)
        {
            throw new SsoException("A different character was selected at CCP. Please select the same character.");
        }
    }

    private static void EnsureAllGranted(ConsentRequest consent, CharacterIdentity identity)
    {
        if (consent.Scopes.Except(identity.GrantedScopes).Any())
        {
            throw new SsoException("CCP did not grant all permissions the selected modules need.");
        }
    }
}
