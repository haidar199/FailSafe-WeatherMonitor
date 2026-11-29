using System;
using System.Collections.Generic;
using System.Text;

using System.Globalization;
using FailSafeWeatherMonitor.Data;
using FailSafeWeatherMonitor.Models;
using Spectre.Console;
using System.Text.Json;

namespace FailSafeWeatherMonitor.Services
{
    public class WeatherService
    {
        private readonly WeatherDbContext _db;

        public WeatherService(WeatherDbContext db)
        {
            _db = db;
        }

        public void ImportFromCsv()
        {
            string filePath =
                Path.Combine(AppContext.BaseDirectory, "weather_data.csv");

            string logPath =
                Path.Combine(AppContext.BaseDirectory, "bad_data.log");

            int imported = 0;
            int rejected = 0;
            int duplicates = 0;

            try
            {
                File.WriteAllText(logPath, string.Empty);

                string[] lines = File.ReadAllLines(filePath);

                foreach (string line in lines.Skip(1))
                {
                    string[] fields = line.Split('\t');

                    if (fields.Length != 4 ||
                        string.IsNullOrWhiteSpace(fields[0]) ||
                        !DateTime.TryParse(
                            fields[1], out DateTime timestamp) ||
                        !double.TryParse(
                            fields[2],
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double temperature) ||
                        !double.TryParse(
                            fields[3],
                            NumberStyles.Float,
                            CultureInfo.InvariantCulture,
                            out double humidity) ||
                        temperature < -80 ||
                        temperature > 60 ||
                        humidity < 0 ||
                        humidity > 100)
                    {
                        File.AppendAllText(
                            logPath,
                            line + Environment.NewLine);

                        rejected++;
                        continue;
                    }

                    string stationName = fields[0].Trim();

                    bool alreadyExists = _db.WeatherDataPoints.Any(
                        weather =>
                            weather.StationName == stationName &&
                            weather.Timestamp == timestamp);

                    if (alreadyExists)
                    {
                        duplicates++;
                        continue;
                    }

                    WeatherDataPoint dataPoint = new WeatherDataPoint
                    {
                        StationName = stationName,
                        Timestamp = timestamp,
                        Temperature = temperature,
                        Humidity = humidity,
                        DataSource = "CSV-File"
                    };

                    _db.WeatherDataPoints.Add(dataPoint);
                    _db.SaveChanges();

                    imported++;
                }

                AnsiConsole.MarkupLine(
                    $"[green]{imported} rows imported.[/]");

                AnsiConsole.MarkupLine(
                    $"[red]{rejected} rows rejected.[/]");

                AnsiConsole.MarkupLine(
                    $"[yellow]{duplicates} duplicates skipped.[/]");
            }
            catch (Exception)
            {
                AnsiConsole.MarkupLine(
                    "[red]The CSV file could not be imported.[/]");
            }
        }

        public void ImportFromApi()
        {
            string url =
                "https://api.open-meteo.com/v1/forecast" +
                "?latitude=57.6832" +
                "&longitude=11.9511" +
                "&current=temperature_2m,relative_humidity_2m" +
                "&timezone=Europe%2FStockholm";

            try
            {
                using HttpClient client = new HttpClient();

                string json = client.GetStringAsync(url).Result;

                OpenMeteoResponse? response =
                    JsonSerializer.Deserialize<OpenMeteoResponse>(json);

                if (response == null || response.Current == null)
                {
                    AnsiConsole.MarkupLine(
                        "[red]The API returned no weather data.[/]");

                    return;
                }

                string stationName = "Goteborg_API";

                bool alreadyExists = _db.WeatherDataPoints.Any(
                    weather =>
                        weather.StationName == stationName &&
                        weather.Timestamp == response.Current.Timestamp);

                if (alreadyExists)
                {
                    AnsiConsole.MarkupLine(
                        "[yellow]This API measurement already exists.[/]");

                    return;
                }

                if (response.Current.Temperature < -80 ||
                    response.Current.Temperature > 60 ||
                    response.Current.Humidity < 0 ||
                    response.Current.Humidity > 100)
                {
                    AnsiConsole.MarkupLine(
                        "[red]The API returned invalid weather data.[/]");

                    return;
                }

                WeatherDataPoint dataPoint = new WeatherDataPoint
                {
                    StationName = stationName,
                    Timestamp = response.Current.Timestamp,
                    Temperature = response.Current.Temperature,
                    Humidity = response.Current.Humidity,
                    DataSource = "API"
                };

                _db.WeatherDataPoints.Add(dataPoint);
                _db.SaveChanges();

                AnsiConsole.MarkupLine("[green]API measurement saved.[/]");
                AnsiConsole.WriteLine($"Station: {dataPoint.StationName}");
                AnsiConsole.WriteLine($"Time: {dataPoint.Timestamp}");
                AnsiConsole.WriteLine($"Temperature: {dataPoint.Temperature} °C");
                AnsiConsole.WriteLine($"Humidity: {dataPoint.Humidity} %");
            }
            catch (Exception)
            {
                AnsiConsole.MarkupLine(
                    "[red]Could not connect to the weather API.[/]");
            }
        }

        public void ShowStatistics()
        {
            List<string> stations = _db.WeatherDataPoints
                .Select(weather => weather.StationName)
                .Distinct()
                .OrderBy(station => station)
                .ToList();

            if (stations.Count == 0)
            {
                AnsiConsole.MarkupLine(
                    "[yellow]There are no measurements in the database.[/]");

                return;
            }

            string selectedStation = AnsiConsole.Prompt(
                new SelectionPrompt<string>()
                    .Title("Choose a weather station:")
                    .PageSize(10)
                    .AddChoices(stations));

            List<WeatherDataPoint> measurements = _db.WeatherDataPoints
                .Where(weather =>
                    weather.StationName == selectedStation)
                .OrderBy(weather => weather.Timestamp)
                .ToList();

            Table measurementTable = new Table();

            measurementTable.AddColumn("Time");
            measurementTable.AddColumn("Temperature");
            measurementTable.AddColumn("Humidity");
            measurementTable.AddColumn("Source");

            foreach (WeatherDataPoint measurement in measurements)
            {
                measurementTable.AddRow(
                    measurement.Timestamp.ToString("yyyy-MM-dd HH:mm"),
                    $"{measurement.Temperature:0.0} °C",
                    $"{measurement.Humidity:0.0} %",
                    measurement.DataSource);
            }

            AnsiConsole.Write(measurementTable);

            double maximum = measurements.Max(
                measurement => measurement.Temperature);

            double minimum = measurements.Min(
                measurement => measurement.Temperature);

            double average = measurements.Average(
                measurement => measurement.Temperature);

            Table statisticsTable = new Table();

            statisticsTable.AddColumn("Minimum");
            statisticsTable.AddColumn("Maximum");
            statisticsTable.AddColumn("Average");

            statisticsTable.AddRow(
                $"{minimum:0.0} °C",
                $"{maximum:0.0} °C",
                $"{average:0.0} °C");

            AnsiConsole.Write(statisticsTable);
        }
    }
}