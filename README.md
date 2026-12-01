# Eve Income Cockpit

Desktop app for EVE Online players: analyse income, assets, contracts, trading, industry and PI from your own ESI data in a traceable way. All data stays local.

Status: in development

## Technology

- .NET 10, Avalonia (MVVM with CommunityToolkit.Mvvm), SQLite.
- Login via EVE SSO (PKCE), tokens encrypted locally.
- Installer and auto-update via GitHub Releases (Velopack), planned from release 0.1.

## Development

Requirement: .NET SDK 10.

```powershell
dotnet build EveIncomeCockpit.slnx
dotnet test --solution EveIncomeCockpit.slnx
dotnet run --project src/EveIncomeCockpit.App
```

## License

MIT, see [LICENSE](LICENSE). EVE Online and all related trademarks are the property of CCP hf. This project is not affiliated with CCP.
