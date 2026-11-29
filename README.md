# FailSafe-WeatherMonitor

Det här är en C#-konsolapplikation som samlar in och visar väderdata. Programmet använder Entity Framework Core för att spara datan i en SQL Server-databas.

## Funktioner

- Importerar historisk väderdata från en CSV-fil.
- Kontrollerar datan och sparar felaktiga rader i `bad_data.log`.
- Hämtar aktuell väderdata för Göteborg från Open-Meteo API.
- Förhindrar att samma mätning sparas flera gånger.
- Visar alla mätningar för en vald station.
- Visar lägsta, högsta och genomsnittliga temperatur.

## Databas

Programmet använder EF Core Code First och SQL Server LocalDB. Databasen skapas med migrationsfilerna i mappen `Migrations`. Anslutningssträngen finns i `appsettings.json`.
