using System;

namespace WeatherApp
{
    public class HourlyForecastItem
    {
        public string Time { get; set; }
        public string Temperature { get; set; }
        public string Icon { get; set; }
        public string RainProbability { get; set; }
    }

    public class DailyForecastItem
    {
        public string DayOfWeek { get; set; }
        public string Date { get; set; }
        public string Icon { get; set; }
        public string MinTemp { get; set; }
        public string MaxTemp { get; set; }
        public string RainProbability { get; set; }
    }
}
