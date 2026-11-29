using System;
using System.Collections.Generic;
using System.Text;

using FailSafeWeatherMonitor.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;

namespace FailSafeWeatherMonitor.Data
{
    public class WeatherDbContext : DbContext
    {
        public DbSet<WeatherDataPoint> WeatherDataPoints { get; set; } = null!;

        protected override void OnConfiguring(DbContextOptionsBuilder optionsBuilder)
        {
            var configuration = new ConfigurationBuilder()
                .SetBasePath(AppContext.BaseDirectory)
                .AddJsonFile("appsettings.json")
                .Build();

            string connectionString =
                configuration.GetConnectionString("DefaultConnection")!;

            optionsBuilder.UseSqlServer(connectionString);
        }

        protected override void OnModelCreating(ModelBuilder modelBuilder)
        {
            modelBuilder.Entity<WeatherDataPoint>()
                .HasIndex(weather =>
                    new { weather.StationName, weather.Timestamp })
                .IsUnique();
        }
    }
}