namespace EveIncomeCockpit.Infrastructure.Wallet;

public enum WalletImportKind
{
    Journal,
    Transactions,
    Contracts,
}

/// <summary>What one imported file brought: its character, kind, lines read and how many were new.</summary>
public sealed record WalletImportResult(string CharacterName, WalletImportKind Kind, int Read, int Added);
