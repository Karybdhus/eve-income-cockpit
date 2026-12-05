namespace EveIncomeCockpit.Infrastructure.Storage.Migrations;

// Group names tell NPC ranks apart (commander, officer, overseer, capital) for the ratting highlights. Groups read
// before have no name yet; they are read again from ESI the next time one of their types is looked up.
internal static class V011GroupNames
{
    public static Migration Migration { get; } = new(
        Version: 11,
        Name: "English names of item groups",
        Statements:
        [
            "ALTER TABLE item_groups ADD COLUMN name_en TEXT;",
        ]);
}
