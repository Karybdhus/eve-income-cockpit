using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Characters;

/// <summary>
/// Everything a login needs, bundled so the flow stays testable without a real browser or CCP.
/// </summary>
public sealed record CharacterLoginServices(
    SsoOptions Options,
    IAuthorizationCodeSource CodeSource,
    Action<Uri> OpenBrowser,
    TokenClient Tokens,
    Func<CancellationToken, Task<SigningKeys>> LoadSigningKeys,
    AccessTokenValidator Validator,
    CharacterStore Characters,
    CharacterModuleStore Modules);
