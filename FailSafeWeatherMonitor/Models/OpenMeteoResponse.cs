using System;
using System.Collections.Generic;
using System.Text;

using System.Text.Json.Serialization;

namespace FailSafeWeatherMonitor.Models
{
    public class OpenMeteoResponse
    {
        [JsonPropertyName("current")]
        public CurrentWeather Current { get; set; } = null!;
    }

    public class CurrentWeather
    {
        [JsonPropertyName("time")]
        public DateTime Timestamp { get; set; }

        [JsonPropertyName("temperature_2m")]
        public double Temperature { get; set; }

        [JsonPropertyName("relative_humidity_2m")]
        public double Humidity { get; set; }
    }
}