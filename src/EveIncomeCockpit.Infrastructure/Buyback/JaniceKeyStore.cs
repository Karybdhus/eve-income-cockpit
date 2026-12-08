using EveIncomeCockpit.Infrastructure.Settings;
using EveIncomeCockpit.Infrastructure.Sso;

namespace EveIncomeCockpit.Infrastructure.Buyback;

/// <summary>
/// The user's own Janice API key, encrypted like the login tokens (Windows: for the user account; Linux: with a key
/// file only the user can read). It never ships with the app and never leaves this machine except in the header of a Janice request.
/// </summary>
/// <remarks>Tests pass their own cipher; the app uses the default one of <see cref="TokenProtector"/>.</remarks>
public sealed class JaniceKeyStore(AppSettingsStore settings, ITokenCipher? cipher = null)
{
    private const string SettingName = "janice.api_key";
    private const string Purpose = "janice-api-key";

    public bool HasKey => Read() is not null;

    public string? Read()
    {
        var stored = settings.Get(SettingName);

        if (string.IsNullOrEmpty(stored))
        {
            return null;
        }

        try
        {
            var protectedKey = Convert.FromBase64String(stored);

            return cipher is null ? TokenProtector.Unprotect(protectedKey, Purpose) : TokenProtector.Unprotect(cipher, protectedKey, Purpose);
        }
        catch (Exception error) when (error is SsoException or FormatException)
        {
            return null;
        }
    }

    public void Save(string key)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(key);

        var protectedKey = cipher is null ? TokenProtector.Protect(key.Trim(), Purpose) : TokenProtector.Protect(cipher, key.Trim(), Purpose);

        settings.Set(SettingName, Convert.ToBase64String(protectedKey));
    }

    public void Remove()
    {
        settings.Set(SettingName, string.Empty);
    }
}
