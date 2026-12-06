namespace EveIncomeCockpit.Infrastructure.Industry;

/// <summary>
/// The stores the industry module reads and writes.
/// </summary>
public sealed record IndustryStores(IndustryJobStore Jobs, BlueprintStore Blueprints, StructureProfileStore Structures)
{
    public static IndustryStores Open(string databasePath, TimeProvider clock)
    {
        return new IndustryStores(new IndustryJobStore(databasePath), new BlueprintStore(databasePath), new StructureProfileStore(databasePath, clock));
    }
}
