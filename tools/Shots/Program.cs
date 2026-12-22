// Renders the app's pages into PNG files, one per page, for layout and value checks.
// Run on a copy of a database only: the app migrates the database it opens.
//
//   dotnet run --project tools/Shots -c Release -- <database copy> <output folder> [theme id] [page numbers, e.g. 3,11]
//
// Optional environment variables:
//   SHOT_PERIOD=<n>  select the n-th fixed period button (0 = today) on pages with a period bar
//   SHOT_TAB=<n>     open the n-th tab of the industry page or the n-th view of the income page
//   SHOT_BYTIME=1    show the trading sales by time instead of by item
//   SHOT_FEES=1      show the trading fees instead; SHOT_SLOT=1 also chooses the last chart column
//   SHOT_PAGES=<n>   then turn that table n pages on, to catch cells the grid reuses
//   SHOT_BOTTOM=1    scroll the page to its end before rendering
//   SHOT_EXPAND=1    expand the first character section on the PI page
//   SHOT_CLOSED=1    show closed buyback contracts and select the first one
//   SHOT_PICKER=1    open the group picker on the buyback page
//   SHOT_LANG=en     render the English texts
//   SHOT_TILES=1     also print every summary tile of a page to the console
//   SHOT_SIZE=<w>x<h> window size in device-independent pixels instead of 1920x1080 (e.g. 1280x720 for 150 % scaling)

using System.Globalization;

using Avalonia;
using Avalonia.Controls;
using Avalonia.Media.Imaging;
using Avalonia.Threading;
using Avalonia.VisualTree;

using EveIncomeCockpit.App;
using EveIncomeCockpit.App.Localization;
using EveIncomeCockpit.App.Preferences;
using EveIncomeCockpit.App.Theming;
using EveIncomeCockpit.App.Updates;
using EveIncomeCockpit.App.ViewModels;
using EveIncomeCockpit.App.Views;

namespace EveIncomeCockpit.Shots;

internal static class Program
{
    private const int DefaultWidth = 1920;
    private const int DefaultHeight = 1080;

    [STAThread]
    public static int Main(string[] args)
    {
        if (args.Length < 2)
        {
            Console.Error.WriteLine("Usage: Shots <database copy> <output folder> [theme id] [page numbers]");
            return 1;
        }

        var database = Path.GetFullPath(args[0]);

        if (IsLiveDatabase(database))
        {
            Console.Error.WriteLine("Refusing to open the app's own database. Copy it first.");
            return 1;
        }

        Directory.CreateDirectory(args[1]);
        AppBuilder.Configure<App.App>().UsePlatformDetect().WithInterFont().SetupWithoutStarting();

        if (Environment.GetEnvironmentVariable("SHOT_LANG") == "en")
        {
            UiText.Language = UiLanguage.English;
        }

        var shell = OpenShell(database, args.Length > 2 && args[2].Length > 0 ? args[2] : null);
        var (width, height) = WindowSize();
        var window = new MainWindow { DataContext = shell, Width = width, Height = height, Position = new PixelPoint(-4000, 0) };
        window.Show();

        var pages = args.Length > 3 ? args[3].Split(',').Select(page => int.Parse(page, CultureInfo.InvariantCulture)).ToHashSet() : null;

        for (var index = 0; index < shell.Navigation.Count; index++)
        {
            if (pages is null || pages.Contains(index))
            {
                Capture(window, shell, index, args[1]);
            }
        }

        window.Close();

        return 0;
    }

    private static (int Width, int Height) WindowSize()
    {
        var parts = Environment.GetEnvironmentVariable("SHOT_SIZE")?.Split('x');

        if (parts is [var width, var height])
        {
            return (int.Parse(width, CultureInfo.InvariantCulture), int.Parse(height, CultureInfo.InvariantCulture));
        }

        return (DefaultWidth, DefaultHeight);
    }

    // The live database sits in the app's data folder; everything else is a copy the tool may migrate.
    private static bool IsLiveDatabase(string path)
    {
        var dataFolder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "EveIncomeCockpitData");

        return path.StartsWith(dataFolder, StringComparison.OrdinalIgnoreCase);
    }

    private static ShellViewModel OpenShell(string database, string? themeId)
    {
        var services = new AppServices(database, TimeProvider.System);
        services.Migrator.Migrate(database);
        var preferences = new UserPreferences(services.Settings);

        if (themeId is not null)
        {
            preferences.ThemeId = themeId;
        }

        var callbacks = new ShellCallbacks(id => ThemeApplier.Apply(Application.Current!, ThemeCatalog.Find(id)), _ => { }, () => Task.FromResult(UpdateResult.UpToDate));

        return new ShellViewModel(services, preferences, callbacks);
    }

    private static void Capture(MainWindow window, ShellViewModel shell, int index, string outputFolder)
    {
        var entry = shell.Navigation[index];
        shell.NavigateCommand.Execute(entry);
        Pump(1500);
        PageSetup.Apply(shell.CurrentPage, Pump);
        ScrollToBottom(window);

        using var bitmap = new RenderTargetBitmap(new PixelSize((int)window.Bounds.Width, (int)window.Bounds.Height));
        bitmap.Render(window);
        bitmap.Save(Path.Combine(outputFolder, $"{index:00}-{FileName(entry.Label)}.png"), PngBitmapEncoderOptions.Default);
        Console.WriteLine($"{index} {entry.Label}");

        if (Environment.GetEnvironmentVariable("SHOT_TILES") == "1")
        {
            PageSetup.PrintTiles(shell.CurrentPage);
        }
    }

    private static void ScrollToBottom(MainWindow window)
    {
        if (Environment.GetEnvironmentVariable("SHOT_BOTTOM") != "1")
        {
            return;
        }

        foreach (var viewer in window.GetVisualDescendants().OfType<ScrollViewer>())
        {
            viewer.ScrollToEnd();
        }

        Pump(1500);
    }

    private static string FileName(string label)
    {
        return string.Concat(label.Where(char.IsLetterOrDigit));
    }

    // Lets bindings, layout and background loads settle before a page is rendered.
    private static void Pump(int milliseconds)
    {
        var end = DateTime.UtcNow.AddMilliseconds(milliseconds);

        while (DateTime.UtcNow < end)
        {
            Dispatcher.UIThread.RunJobs();
            Thread.Sleep(50);
        }
    }
}
