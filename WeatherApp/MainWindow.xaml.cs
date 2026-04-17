using System;
using System.Collections.Generic;
using System.Linq;
using System.Net.Http;
using System.Text.Json;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Input;
using System.Windows.Media;

namespace WeatherApp
{
    public partial class MainWindow : Window
    {
        private static readonly HttpClient client = new HttpClient();

        public MainWindow()
        {
            InitializeComponent();
            _ = DetectLocationAndLoadWeatherAsync();
        }

        private async Task DetectLocationAndLoadWeatherAsync()
        {
            try
            {
                ShowLoading(true);
                // Call IP Geolocation
                var ipGeoUrl = "http://ip-api.com/json/";
                var ipGeoJson = await client.GetStringAsync(ipGeoUrl);
                var ipGeoData = JsonSerializer.Deserialize<IpGeolocationResponse>(ipGeoJson);

                if (ipGeoData != null && ipGeoData.Status == "success")
                {
                    string displayName = $"{ipGeoData.City}, {ipGeoData.Country}";
                    await FetchAndDisplayWeatherAsync(displayName, ipGeoData.Latitude, ipGeoData.Longitude);
                }
                else
                {
                    await LoadWeatherDataAsync("London"); // Fallback
                }
            }
            catch
            {
                await LoadWeatherDataAsync("London"); // Fallback
            }
        }

        private void Window_MouseLeftButtonDown(object sender, MouseButtonEventArgs e)
        {
            if (e.ButtonState == MouseButtonState.Pressed)
            {
                DragMove();
            }
        }

        private void CloseButton_Click(object sender, RoutedEventArgs e)
        {
            Application.Current.Shutdown();
        }

        private bool isDarkMode = true;

        private void ThemeToggle_Click(object sender, RoutedEventArgs e)
        {
            isDarkMode = !isDarkMode;
            if (isDarkMode)
            {
                // Set to Dark Theme
                var bgGradient = new LinearGradientBrush();
                bgGradient.StartPoint = new Point(0, 0);
                bgGradient.EndPoint = new Point(0, 1);
                bgGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#0066cc"), 0));
                bgGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#002244"), 1));

                this.Resources["AppBackground"] = bgGradient;
                this.Resources["PanelBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#22ffffff"));
                this.Resources["SearchBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#44ffffff"));
                this.Resources["BarBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#55ffffff"));
                this.Resources["PrimaryText"] = new SolidColorBrush(Colors.White);
                this.Resources["SecondaryText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#DDDDDD"));
                this.Resources["AccentText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#88CCFF"));
            }
            else
            {
                // Set to Light Theme
                var bgGradient = new LinearGradientBrush();
                bgGradient.StartPoint = new Point(0, 0);
                bgGradient.EndPoint = new Point(0, 1);
                bgGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#87CEEB"), 0)); // Sky Blue
                bgGradient.GradientStops.Add(new GradientStop((Color)ColorConverter.ConvertFromString("#E0F6FF"), 1)); // Light Blue

                this.Resources["AppBackground"] = bgGradient;
                this.Resources["PanelBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#55ffffff"));
                this.Resources["SearchBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#88ffffff"));
                this.Resources["BarBackground"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#88000000"));
                this.Resources["PrimaryText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#111111"));
                this.Resources["SecondaryText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#444444"));
                this.Resources["AccentText"] = new SolidColorBrush((Color)ColorConverter.ConvertFromString("#004488"));
            }
        }

        private async void SearchTextBox_KeyDown(object sender, KeyEventArgs e)
        {
            if (e.Key == Key.Enter)
            {
                string city = SearchTextBox.Text.Trim();
                if (!string.IsNullOrEmpty(city))
                {
                    await LoadWeatherDataAsync(city);
                }
            }
        }

        private void ScrollViewer_PreviewMouseWheel(object sender, MouseWheelEventArgs e)
        {
            if (sender is System.Windows.Controls.ScrollViewer scrollViewer)
            {
                if (e.Delta > 0)
                {
                    scrollViewer.LineLeft();
                    scrollViewer.LineLeft();
                    scrollViewer.LineLeft();
                }
                else
                {
                    scrollViewer.LineRight();
                    scrollViewer.LineRight();
                    scrollViewer.LineRight();
                }
                e.Handled = true;
            }
        }

        private async Task LoadWeatherDataAsync(string city)
        {
            try
            {
                ShowLoading(true);
                
                // 1. Get Coordinates
                var geoUrl = $"https://geocoding-api.open-meteo.com/v1/search?name={Uri.EscapeDataString(city)}&count=1&language=en&format=json";
                var geoJson = await client.GetStringAsync(geoUrl);
                var geoData = JsonSerializer.Deserialize<GeocodingResponse>(geoJson);

                if (geoData?.Results == null || geoData.Results.Count == 0)
                {
                    ShowError("City not found.");
                    return;
                }

                var location = geoData.Results[0];
                string displayName = $"{location.Name}, {location.Country}";

                await FetchAndDisplayWeatherAsync(displayName, location.Latitude, location.Longitude);
            }
            catch (Exception ex)
            {
                ShowError($"Error: {ex.Message}");
            }
        }

        private async Task FetchAndDisplayWeatherAsync(string displayName, double latitude, double longitude)
        {
            try
            {
                // 2. Get Weather Data
                var weatherUrl = $"https://api.open-meteo.com/v1/forecast?latitude={latitude}&longitude={longitude}&current=temperature_2m,relative_humidity_2m,weather_code,wind_speed_10m&hourly=temperature_2m,precipitation_probability,weather_code&daily=weather_code,temperature_2m_max,temperature_2m_min,precipitation_probability_max&timezone=auto";
                var weatherJson = await client.GetStringAsync(weatherUrl);
                var weatherData = JsonSerializer.Deserialize<WeatherResponse>(weatherJson);

                if (weatherData == null)
                {
                    ShowError("Failed to parse weather data.");
                    return;
                }

                // 2.5 Get AQI Data
                AqiResponse aqiData = null;
                try
                {
                    var aqiUrl = $"https://air-quality-api.open-meteo.com/v1/air-quality?latitude={latitude}&longitude={longitude}&current=us_aqi";
                    var aqiJson = await client.GetStringAsync(aqiUrl);
                    aqiData = JsonSerializer.Deserialize<AqiResponse>(aqiJson);
                }
                catch { } // Ignore if AQI fails, don't break weather

                // 3. Update UI
                UpdateUI(displayName, weatherData, aqiData);
                ShowLoading(false);
            }
            catch (Exception ex)
            {
                ShowError($"Error: {ex.Message}");
            }
        }

        private void UpdateUI(string cityName, WeatherResponse data, AqiResponse aqiData = null)
        {
            // Current Weather
            CityTextBlock.Text = cityName;
            CurrentTempTextBlock.Text = $"{Math.Round(data.Current.Temperature)}°";
            CurrentDescTextBlock.Text = GetWeatherDescription(data.Current.WeatherCode);
            HumidityTextBlock.Text = $"💧 {data.Current.RelativeHumidity}%";
            
            AlertBorder.Visibility = Visibility.Collapsed;
            string alertMsg = "";
            string alertColor = "#55FF8800"; // Default Warning Orange

            // For current High/Low, we can take the first item of daily forecast
            if (data.Daily?.TemperatureMax?.Count > 0 && data.Daily?.TemperatureMin?.Count > 0)
            {
                HighLowTextBlock.Text = $"H:{Math.Round(data.Daily.TemperatureMax[0])}°  L:{Math.Round(data.Daily.TemperatureMin[0])}°";

                // Rain Probability
                if (data.Daily.PrecipitationProbabilityMax?.Count > 0)
                {
                    int rainChance = data.Daily.PrecipitationProbabilityMax[0];
                    RainChanceTextBlock.Text = $"☔ {rainChance}%";

                    if (rainChance >= 50)
                    {
                        alertMsg = "Rain expected today ☔";
                        alertColor = "#8800AAFF"; // Blue tint for rain
                    }
                }

                // High/Low Temperature Warnings (Overrides Rain alert)
                if (data.Daily.TemperatureMax[0] >= 35)
                {
                    alertMsg = "High temperature warning 🔥";
                    alertColor = "#88FF3300"; // Red tint
                }
                else if (data.Daily.TemperatureMin[0] <= 0)
                {
                    alertMsg = "Freezing temperature warning ❄️";
                    alertColor = "#880088FF";
                }
            }

            // AQI
            if (aqiData?.Current != null)
            {
                int aqi = aqiData.Current.UsAqi;
                string level = "";
                string suggestion = "";
                string aqiColorStr = "#88CCFF"; // Default

                if (aqi <= 50) { level = "Good 🍃"; suggestion = "Air is fresh and clean."; aqiColorStr = "#44AA44"; }
                else if (aqi <= 100) { level = "Moderate 🟨"; suggestion = "Acceptable air quality."; aqiColorStr = "#FFAA00"; }
                else if (aqi <= 150) { level = "Poor 🟠"; suggestion = "Sensitive groups should avoid outdoors."; aqiColorStr = "#FF6600"; }
                else { level = "Hazardous 🔴"; suggestion = "Wear mask. Avoid outdoor activities!"; aqiColorStr = "#FF0000"; }

                AqiTextBlock.Text = $"AQI: {aqi} ({level})";
                AqiDescTextBlock.Text = suggestion;
                AqiDescTextBlock.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(aqiColorStr));
                
                // If AQI is hazardous, override everything and trigger alert
                if (aqi > 150)
                {
                    alertMsg = "Air Quality Alert 😷 Wear a mask!";
                    alertColor = "#88FF0000";
                }
            }
            else
            {
                AqiTextBlock.Text = "AQI: N/A";
                AqiDescTextBlock.Text = "";
            }

            // Display alert if any condition was met
            if (!string.IsNullOrEmpty(alertMsg))
            {
                AlertTextBlock.Text = alertMsg;
                AlertBorder.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(alertColor));
                AlertBorder.Visibility = Visibility.Visible;
            }

            // Hourly Forecast - Next 24 hours starting from current time
            var hourlyItems = new List<HourlyForecastItem>();
            string nowFormat = DateTime.Now.ToString("yyyy-MM-ddTHH:00");
            
            int startIndex = data.Hourly.Time.FindIndex(t => string.Compare(t, nowFormat) >= 0);
            if (startIndex < 0) startIndex = 0; // fallback

            for (int i = startIndex; i < startIndex + 24 && i < data.Hourly.Time.Count; i += 2) // Skip every hour to not cram UI, every 2 hours is good
            {
                DateTime dt = DateTime.Parse(data.Hourly.Time[i]);
                hourlyItems.Add(new HourlyForecastItem
                {
                    Time = i == startIndex ? "Now" : dt.ToString("htt"),
                    Temperature = $"{Math.Round(data.Hourly.Temperature[i])}°",
                    Icon = GetWeatherIcon(data.Hourly.WeatherCode[i]),
                    RainProbability = data.Hourly.PrecipitationProbability[i] > 0 ? $"{data.Hourly.PrecipitationProbability[i]}%" : ""
                });
            }
            HourlyItemsControl.ItemsSource = hourlyItems;

            // Daily Forecast - 7 Days
            var dailyItems = new List<DailyForecastItem>();
            for (int i = 0; i < data.Daily.Time.Count && i < 7; i++)
            {
                DateTime dt = DateTime.Parse(data.Daily.Time[i]);
                dailyItems.Add(new DailyForecastItem
                {
                    DayOfWeek = i == 0 ? "Today" : dt.ToString("ddd"),
                    Date = dt.ToString("M/d"),
                    Icon = GetWeatherIcon(data.Daily.WeatherCode[i]),
                    MinTemp = $"{Math.Round(data.Daily.TemperatureMin[i])}°",
                    MaxTemp = $"{Math.Round(data.Daily.TemperatureMax[i])}°",
                    RainProbability = data.Daily.PrecipitationProbabilityMax[i] > 0 ? $"{data.Daily.PrecipitationProbabilityMax[i]}%" : ""
                });
            }
            DailyItemsControl.ItemsSource = dailyItems;
        }

        private void ShowLoading(bool isLoading)
        {
            LoadingGrid.Visibility = isLoading ? Visibility.Visible : Visibility.Collapsed;
            ErrorTextBlock.Visibility = Visibility.Collapsed;
        }

        private void ShowError(string message)
        {
            LoadingGrid.Visibility = Visibility.Collapsed;
            ErrorTextBlock.Text = message;
            ErrorTextBlock.Visibility = Visibility.Visible;
        }

        private string GetWeatherIcon(int code)
        {
            return code switch
            {
                0 => "☀️", // Clear sky
                1 => "🌤️", // Mainly clear
                2 => "⛅", // Partly cloudy
                3 => "☁️", // Overcast
                45 or 48 => "🌫️", // Fog
                51 or 53 or 55 => "🌦️", // Drizzle
                56 or 57 => "🌧️", // Freezing Drizzle
                61 or 63 or 65 => "🌧️", // Rain
                66 or 67 => "🌧️", // Freezing Rain
                71 or 73 or 75 => "❄️", // Snow fall
                77 => "❄️", // Snow grains
                80 or 81 or 82 => "🌦️", // Rain showers
                85 or 86 => "🌨️", // Snow showers
                95 => "⛈️", // Thunderstorm
                96 or 99 => "⛈️", // Thunderstorm with hail
                _ => "❓"
            };
        }

        private string GetWeatherDescription(int code)
        {
            return code switch
            {
                0 => "Clear sky",
                1 => "Mainly clear",
                2 => "Partly cloudy",
                3 => "Overcast",
                45 or 48 => "Fog",
                51 or 53 or 55 => "Drizzle",
                56 or 57 => "Freezing Drizzle",
                61 => "Slight Rain",
                63 => "Moderate Rain",
                65 => "Heavy Rain",
                66 or 67 => "Freezing Rain",
                71 => "Slight Snow",
                73 => "Moderate Snow",
                75 => "Heavy Snow",
                77 => "Snow grains",
                80 or 81 or 82 => "Rain showers",
                85 or 86 => "Snow showers",
                95 => "Thunderstorm",
                96 or 99 => "Thunderstorm heavy",
                _ => "Unknown"
            };
        }
    }
}