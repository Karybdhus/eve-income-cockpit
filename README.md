# Eve Income Cockpit

Desktop app for Windows and Linux, for EVE Online players: analyse income, assets, contracts, trading, industry and PI from your own ESI data in a traceable way. All data stays local.

Status: in development

## Technology

- .NET 10, Avalonia (MVVM with CommunityToolkit.Mvvm), SQLite.
- Login via EVE SSO (PKCE), tokens encrypted locally.
- Installer and auto-update via GitHub Releases (Velopack).

## Installation

Download from the latest [release](https://github.com/Karybdhus/eve-income-cockpit/releases):

- Windows: `EveIncomeCockpit-win-Setup.exe`, run it. Installs into your user profile without admin rights.
- Linux (x64): `EveIncomeCockpit.AppImage`, make it executable (`chmod +x`) and start it.

The app checks for updates at startup and applies them on the next start. Your data (database, tokens, settings) is kept outside the installation folder. Builds are not code-signed yet, so Windows SmartScreen may ask for confirmation ("More info", "Run anyway").

## Development

Requirement: .NET SDK 10.

```powershell
dotnet build EveIncomeCockpit.slnx
dotnet test --solution EveIncomeCockpit.slnx
dotnet run --project src/EveIncomeCockpit.Desktop
```

## Releasing

1. Push a version tag, e.g. `git tag v0.1.0` and `git push origin v0.1.0`.
2. The release workflow builds, tests and packs Windows and Linux and uploads both into one draft release. Versions below 1.0 and versions with a suffix (`v1.1.0-beta.1`) become pre-releases (betas), all others stable releases.
3. Review the draft on GitHub and publish it; only then does the auto-update see it. Installations receive stable releases, and betas too when "Receive beta versions" is on in the settings (default for 0.x and beta installations).

A local installer build for testing: `./tools/pack-release.ps1 -Version 0.1.1-local.1` (output in `Releases/Test/`). It installs as "Eve Income Cockpit Test" beside the released app, with its own data.

## License

MIT, see [LICENSE](LICENSE). EVE Online and all related trademarks are the property of CCP hf. This project is not affiliated with CCP.
