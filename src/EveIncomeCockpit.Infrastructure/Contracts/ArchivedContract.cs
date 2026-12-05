using EveIncomeCockpit.Core.Contracts;

namespace EveIncomeCockpit.Infrastructure.Contracts;

/// <summary>A contract from an archive export, with its items when the archive had them.</summary>
public sealed record ArchivedContract(Contract Contract, IReadOnlyList<ContractItem>? Items);
