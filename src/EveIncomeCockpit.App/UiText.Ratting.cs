using EveIncomeCockpit.Core.Ratting;

namespace EveIncomeCockpit.App;

/// <summary>
/// Texts of the ratting page.
/// </summary>
public static partial class UiText
{
    public static string Ratting => "Ratting";
    public static string RattingTotal => T("Ratting inkl. Loot", "Ratting incl. loot");
    public static string RattingTotalNote => T(
        "Kopfgelder nach Corp-Steuer, ESS-Auszahlungen ins eigene Wallet, verkaufter Loot und verkaufte Eskalationen, abzüglich gekaufter und verbrauchter Schlüssel (Cipher) und Filamente. Ein Drop zählt erst, wenn er verkauft ist.",
        "Bounties after corporation tax, ESS payouts into an own wallet, loot sold and escalations sold, minus bought keys (ciphers) and filaments used up. A drop only counts once it is sold.");
    public static string ConsumedGoodsDetail(decimal consumed)
    {
        return consumed != 0m
            ? T($"darin verbrauchte Schlüssel und Filamente {ShortIsk(consumed)}", $"incl. keys and filaments used up {ShortIsk(consumed)}")
            : "";
    }

    public static string Bounties => T("Kopfgelder", "Bounties");
    public static string BountiesNote => T("Ausgezahlte Kopfgelder abzüglich der Steuer, die die Corp und CONCORD einbehalten.", "Paid bounties minus the tax kept by the corporation and CONCORD.");
    public static string EssPayouts => T("ESS-Auszahlungen", "ESS payouts");
    public static string EssPayoutsNote => T("Nur belegte Auszahlungen ins Wallet eines eigenen Charakters.", "Only proven payouts into the wallet of an own character.");
    public static string LootSales => T("Lootverkäufe", "Loot sales");
    public static string LootSalesNote => T(
        "Verkaufte Drops auf dem Markt und per Vertrag, nach Steuern und Gebühren, egal welcher Charakter verkauft. Startbestand ist nie Loot.",
        "Drops sold on the market and by contract, after taxes and fees, whichever character sold them. Opening stock is never loot.");
    public static string EscalationSales => T("Eskalationsverkäufe", "Escalation sales");
    public static string EscalationSalesNote => T(
        "Eskalationen, die du an andere Spieler verkauft hast. Sie zählen, sobald du die Zahlung unter „Zu prüfen“ als Eskalation-Verkauf zuweist.",
        "Escalations you sold to other players. They count once you assign the payment as escalation sale under \"To review\".");
    public static string RattingCourse => T("Verlauf nach Tagen", "Course by day");
    public static string RattingCourseLegend => T("Blau: Kopfgelder netto · Gelb: ESS · Rosa: Loot · Violett: Eskalationen", "Blue: net bounties · Yellow: ESS · Pink: loot · Violet: escalations");
    public static string SpecialDrops => T("Besondere Drops", "Special drops");
    public static string SpecialKills => T("Besondere Kills", "Special kills");
    public static string NoSpecialDrops => T("Keine besonderen Drops im Zeitraum.", "No special drops in this period.");
    public static string NoSpecialKills => T("Keine besonderen Kills im Zeitraum.", "No special kills in this period.");
    public static string RattingEntries => T("Ratting-Buchungen", "Ratting entries");
    public static string NoRattingEntries => T("Keine Ratting-Buchungen im Zeitraum.", "No ratting entries in this period.");

    public static string BountiesDetail(RattingBalance balance)
    {
        ArgumentNullException.ThrowIfNull(balance);

        return T($"brutto {ShortIsk(balance.Bounties)} · Steuer {ShortIsk(balance.BountyTax)}", $"gross {ShortIsk(balance.Bounties)} · tax {ShortIsk(balance.BountyTax)}");
    }

    /// <summary>The value of drops still owned is wealth, so the tile names it apart from the sales.</summary>
    public static string UnsoldDrops(decimal? value)
    {
        return value is { } known
            ? T($"noch unverkauft: {ShortIsk(known)} Jita-Wert (Vermögen, keine Einnahme)", $"still unsold: {ShortIsk(known)} Jita value (wealth, not income)")
            : "";
    }

    public static string RattingKindName(RattingIncomeKind kind)
    {
        return kind switch
        {
            RattingIncomeKind.Bounty => T("Kopfgeld", "Bounty"),
            RattingIncomeKind.BountyTax => T("Kopfgeldsteuer", "Bounty tax"),
            RattingIncomeKind.Ess => T("ESS-Auszahlung", "ESS payout"),
            RattingIncomeKind.EscalationSale => T("Eskalation-Verkauf", "Escalation sale"),
            _ => T("Lootverkauf", "Loot sale"),
        };
    }

    public static string NpcRankName(NpcRank rank)
    {
        return rank switch
        {
            NpcRank.Commander => T("Faction-Spawns", "Faction spawns"),
            NpcRank.Officer => T("Officer", "Officers"),
            NpcRank.Overseer => T("Deadspace-Overseer", "Deadspace overseers"),
            _ => T("Capitals", "Capitals"),
        };
    }
}
