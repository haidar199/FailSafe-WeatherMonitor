using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Services;
using Spectre.Console;

using WeatherDbContext db = new WeatherDbContext();

WeatherService weatherService = new WeatherService(db);

bool running = true;

while (running)
{
    AnsiConsole.Clear();

    string choice = AnsiConsole.Prompt(
        new SelectionPrompt<string>()
            .Title("[bold blue]FailSafe WeatherMonitor[/]")
            .AddChoices(
                "Import historical data from CSV",
                "Get live data from API",
                "Show weather statistics",
                "Exit"));

    AnsiConsole.Clear();

    switch (choice)
    {
        case "Import historical data from CSV":
            weatherService.ImportFromCsv();
            break;

        case "Get live data from API":
            weatherService.ImportFromApi();
            break;

        case "Show weather statistics":
            weatherService.ShowStatistics();
            break;

        case "Exit":
            running = false;
            break;
    }

    if (running)
    {
        AnsiConsole.MarkupLine(
            "\n[grey]Press any key to return to the menu.[/]");

        Console.ReadKey();
    }
}