using System.Collections;
using System.Globalization;

using EveIncomeCockpit.App.ViewModels.Buyback;
using EveIncomeCockpit.App.ViewModels.Colonies;
using EveIncomeCockpit.App.ViewModels.Income;
using EveIncomeCockpit.App.ViewModels.Industry;
using EveIncomeCockpit.App.ViewModels.Trading;

namespace EveIncomeCockpit.Shots;

/// <summary>Puts a page into the state the environment variables ask for, before it is rendered.</summary>
internal static class PageSetup
{
    public static void Apply(object? page, Action<int> pump)
    {
        if (Environment.GetEnvironmentVariable("SHOT_PERIOD") is { } period
            && page?.GetType().GetProperty("Period")?.GetValue(page) is PeriodSelectorViewModel selector)
        {
            selector.SelectCommand.Execute(selector.Fixed[int.Parse(period, CultureInfo.InvariantCulture)]);
            pump(2500);
        }

        if (Environment.GetEnvironmentVariable("SHOT_TAB") is { } tab && page is IndustryPageViewModel industry)
        {
            industry.Tab = (IndustryTab)int.Parse(tab, CultureInfo.InvariantCulture);
            pump(1500);
        }

        if (Environment.GetEnvironmentVariable("SHOT_TAB") is { } view && page is IncomePaymentsViewModel payments)
        {
            payments.ShowViewCommand.Execute((IncomeView)int.Parse(view, CultureInfo.InvariantCulture));
            pump(1500);
        }

        if (Environment.GetEnvironmentVariable("SHOT_EXPAND") == "1" && page is ColonyPageViewModel colonies && colonies.Characters.Count > 0)
        {
            colonies.Characters[0].IsExpanded = true;
            pump(1500);
        }

        if (Environment.GetEnvironmentVariable("SHOT_FEES") == "1" && page is TradingPageViewModel fees)
        {
            fees.ShowFeesCommand.Execute(null);
            fees.SelectSlotCommand.Execute(Environment.GetEnvironmentVariable("SHOT_SLOT") == "1" && fees.Slots.Count > 0 ? fees.Slots[^1].Start : null);
            pump(1500);
        }

        if (Environment.GetEnvironmentVariable("SHOT_BYTIME") == "1" && page is TradingPageViewModel trading)
        {
            trading.ShowByTimeCommand.Execute(null);
            pump(1500);

            for (var turn = 0; turn < int.Parse(Environment.GetEnvironmentVariable("SHOT_PAGES") ?? "0", CultureInfo.InvariantCulture); turn++)
            {
                trading.SalesTable.NextPageCommand.Execute(null);
                pump(800);
            }
        }

        if (page is BuybackPageViewModel buyback)
        {
            ApplyBuyback(buyback, pump);
        }
    }

    public static void PrintTiles(object? page)
    {
        if (page is null)
        {
            return;
        }

        foreach (var property in page.GetType().GetProperties().Where(property => property.PropertyType != typeof(string)))
        {
            if (property.GetValue(page) is not IEnumerable items)
            {
                continue;
            }

            foreach (var tile in items.OfType<KpiTileViewModel>())
            {
                Console.WriteLine($"   [{property.Name}] {tile.Label} = {tile.Value} | {tile.Detail}");
            }
        }
    }

    private static void ApplyBuyback(BuybackPageViewModel buyback, Action<int> pump)
    {
        if (Environment.GetEnvironmentVariable("SHOT_CLOSED") == "1")
        {
            buyback.ShowClosed = true;
            pump(800);

            if (buyback.Table.Rows.Count > 0)
            {
                buyback.Table.SelectedRow = buyback.Table.Rows[0];
                pump(800);
            }
        }

        if (Environment.GetEnvironmentVariable("SHOT_PICKER") == "1")
        {
            buyback.PickGroupsCommand.Execute(null);
            pump(2500);
        }
    }
}
