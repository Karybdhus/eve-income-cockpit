using EveIncomeCockpit.Infrastructure.Characters;

namespace EveIncomeCockpit.App.ViewModels;

/// <summary>
/// One character in the list, as shown to the user.
/// </summary>
public sealed class CharacterRowViewModel(CharacterRecord record)
{
    public string CharacterId { get; } = record.CharacterId;

    public string Name { get; } = record.Name;

    public string Status { get; } = record.IsConnected ? UiText.Connected : UiText.Disconnected;

    public string Modules { get; } = record.EnabledModules.Count == 0
        ? UiText.NoModules
        : string.Join(", ", record.EnabledModules);

    public bool IsConnected { get; } = record.IsConnected;
}
