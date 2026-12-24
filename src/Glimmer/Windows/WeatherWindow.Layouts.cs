using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Data;
using System.Windows.Media;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class WeatherWindow
{
    private WeatherWidgetLayout _widgetLayout;

    private void UpdateWidgetLayout(WeatherReport report, WeatherWidgetLayout layout)
    {
        bool standard = layout == WeatherWidgetLayout.Standard;
        StandardWeather.Visibility = standard ? Visibility.Visible : Visibility.Collapsed;
        AlternateWeather.Visibility = standard ? Visibility.Collapsed : Visibility.Visible;
        AlternateWeather.Content = layout switch
        {
            WeatherWidgetLayout.SingleLine => BuildSingleLine(report),
            WeatherWidgetLayout.LargeTemperature => BuildLargeTemperature(report),
            WeatherWidgetLayout.ThreeDays => BuildThreeDays(report),
            _ => null,
        };
    }

    private FrameworkElement BuildSingleLine(WeatherReport report)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(WeatherIcon(report.Now.Text, 16));
        row.Children.Add(WeatherText(Temperature(report.Now.Temp), 20, TempText, bold: true));
        row.Children.Add(WeatherText(report.Now.Text, 13, ConditionText, left: 8));
        if (report.Days.FirstOrDefault() is { } day)
            row.Children.Add(WeatherText(TemperatureRange(day), 12, DetailText, left: 10));
        return row;
    }

    private FrameworkElement BuildLargeTemperature(WeatherReport report)
    {
        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(WeatherText(Temperature(report.Now.Temp), 38, TempText, bold: true));
        var details = new StackPanel { VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(14, 0, 0, 0) };
        details.Children.Add(WeatherText(report.Now.Text, 14, ConditionText, bold: true));
        if (report.Days.FirstOrDefault() is { } day)
            details.Children.Add(WeatherText(TemperatureRange(day), 12, DetailText));
        row.Children.Add(details);
        return row;
    }

    private FrameworkElement BuildThreeDays(WeatherReport report)
    {
        if (report.Days.Count == 0)
        {
            var current = new StackPanel();
            current.Children.Add(BuildSingleLine(report));
            current.Children.Add(WeatherText("暂无三日预报", 11, DetailText));
            return current;
        }

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        for (int i = 0; i < 3; i++)
        {
            var day = i < report.Days.Count ? report.Days[i] : null;
            var column = new StackPanel { MinWidth = 56, Margin = new Thickness(i == 0 ? 0 : 13, 0, 0, 0) };
            var label = WeatherText(DayLabel(day, i), 11, DetailText);
            label.HorizontalAlignment = HorizontalAlignment.Center;
            column.Children.Add(label);
            var icon = WeatherIcon(day?.TextDay ?? "", 18);
            icon.Margin = new Thickness(0, 3, 0, 3);
            icon.HorizontalAlignment = HorizontalAlignment.Center;
            column.Children.Add(icon);
            var range = WeatherText(day == null ? "—" : TemperatureRange(day), 13, TempText, bold: true);
            range.HorizontalAlignment = HorizontalAlignment.Center;
            column.Children.Add(range);
            row.Children.Add(column);
        }
        return row;
    }

    private TextBlock WeatherIcon(string condition, double size)
    {
        string symbol = condition switch
        {
            var text when text.Contains("雷") => "ϟ",
            var text when text.Contains("雪") || text.Contains("冰") => "❄",
            var text when text.Contains("雨") => "☂",
            var text when text.Contains("晴") => "☀",
            var text when text.Contains("云") || text.Contains("阴") => "☁",
            var text when text.Contains("雾") || text.Contains("霾") => "≋",
            _ => "—",
        };
        var icon = WeatherText(symbol, size, ConditionText);
        icon.FontFamily = new FontFamily("Segoe UI Symbol");
        icon.Margin = new Thickness(0, 0, 8, 0);
        return icon;
    }

    private static string Temperature(string value) => string.IsNullOrWhiteSpace(value) ? "—" : $"{value}°";

    private static string TemperatureRange(WeatherDay day) => $"{Temperature(day.TempMin)}~{Temperature(day.TempMax)}";

    private static string DayLabel(WeatherDay? day, int index)
    {
        if (day != null && DateTime.TryParseExact(day.Date, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var date))
        {
            int offset = (date.Date - DateTime.Today).Days;
            return offset switch { 0 => "今天", 1 => "明天", 2 => "后天", _ => date.ToString("M/d") };
        }
        return index switch { 0 => "今天", 1 => "明天", _ => "后天" };
    }

    private static TextBlock WeatherText(string value, double size, TextBlock source, bool bold = false, double left = 0)
    {
        var text = new TextBlock
        {
            Text = value,
            FontFamily = source.FontFamily,
            FontSize = size,
            FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(left, 0, 0, 0),
        };
        text.SetBinding(TextBlock.ForegroundProperty, new Binding(nameof(TextBlock.Foreground)) { Source = source });
        text.SetBinding(UIElement.EffectProperty, new Binding(nameof(UIElement.Effect)) { Source = source });
        return text;
    }
}
