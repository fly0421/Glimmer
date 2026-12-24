using System;
using System.Globalization;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using Glimmer.Interop;
using Glimmer.Services;

namespace Glimmer.Windows;

internal sealed class WeatherForecastWindow : Window
{
    private readonly Border _card = new() { CornerRadius = new CornerRadius(16), BorderThickness = new Thickness(1), Padding = new Thickness(18, 14, 18, 14) };
    private readonly StackPanel _body = new();
    private Brush _text = Brushes.White, _detail = Brushes.LightGray, _accent = Brushes.LightSkyBlue;

    private readonly bool _showCurrentOnly;

    internal WeatherForecastWindow(bool showCurrentOnly = false)
    {
        _showCurrentOnly = showCurrentOnly;
        Title = showCurrentOnly ? "当前天气详情" : "三日天气详情";
        Width = showCurrentOnly ? 270 : 430;
        SizeToContent = SizeToContent.Height;
        WindowStyle = WindowStyle.None; AllowsTransparency = true; Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize; ShowInTaskbar = false; ShowActivated = false; Focusable = false;
        FontFamily = new FontFamily("Microsoft YaHei UI");
        WindowStartupLocation = WindowStartupLocation.Manual;
        _card.Child = _body; Content = _card;
        SourceInitialized += (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int style = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE,
                style | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_NOACTIVATE);
        };
    }

    internal void SetAppearance(Brush background, Brush border, Brush text, Brush detail, Brush accent)
    {
        _card.Background = background == Brushes.Transparent ? new SolidColorBrush(Color.FromRgb(25, 31, 42)) : background;
        _card.BorderBrush = border;
        _text = text; _detail = detail; _accent = accent;
    }

    internal void SetReport(WeatherReport report)
    {
        _body.Children.Clear();
        if (_showCurrentOnly)
        {
            var now = report.Now;
            _body.Children.Add(Text(now.City, 16, _accent, true));
            _body.Children.Add(Text($"{Value(now.Text)}  {Value(now.Temp)}°  ·  体感 {Value(now.FeelsLike)}°", 13, _text));
            _body.Children.Add(Text($"{Value(now.WindDir)} {Value(now.WindScale)} 级  ·  湿度 {Value(now.Humidity)}%", 12, _detail));
            if (report.Days.FirstOrDefault() is { } today)
            {
                _body.Children.Add(Text($"今天 {Value(today.TempMin)}°~{Value(today.TempMax)}°  ·  降水 {Value(today.Precip)} mm", 12, _detail));
            }
            return;
        }
        _body.Children.Add(Text(report.Now.City + " · 三日天气", 16, _accent, true));
        _body.Children.Add(Text($"现在 {report.Now.Text}  {report.Now.Temp}°  ·  体感 {report.Now.FeelsLike}°", 12, _text));
        _body.Children.Add(Text("三日预报包含今天，以卡片日期为准", 10, _detail));
        var days = report.Days.Take(3).ToArray();
        if (days.Length == 0)
            _body.Children.Add(Text("三日预报暂不可用，请稍后刷新天气。", 12, _detail));
        foreach (WeatherDay day in days)
        {
            var section = new StackPanel { Margin = new Thickness(0, 10, 0, 0) };
            section.Children.Add(new Border { Height = 1, Opacity = .25, Background = _detail, Margin = new Thickness(0, 0, 0, 8) });
            var heading = new DockPanel();
            var temperature = Text($"{Value(day.TempMin)}° ～ {Value(day.TempMax)}°", 14, _accent, true);
            temperature.HorizontalAlignment = HorizontalAlignment.Right;
            DockPanel.SetDock(temperature, Dock.Right); heading.Children.Add(temperature);
            heading.Children.Add(Text(DayLabel(day.Date), 13, _text, true));
            section.Children.Add(heading);
            section.Children.Add(Text($"白天 {Value(day.TextDay)}   ·   夜间 {Value(day.TextNight)}", 12, _text));
            section.Children.Add(Text($"{Value(day.WindDir)} {Value(day.WindScale)} 级   ·   湿度 {Value(day.Humidity)}%   ·   降水 {Value(day.Precip)} mm", 11, _detail));
            section.Children.Add(Text($"日出 {Value(day.Sunrise)}   ·   日落 {Value(day.Sunset)}   ·   紫外线指数 {Value(day.UvIndex)}", 11, _detail));
            _body.Children.Add(section);
        }
        _body.Children.Add(Text("移开鼠标收起 · 数据随天气刷新", 10, _detail));
    }

    internal static string DayLabel(string value)
    {
        if (!DateTime.TryParseExact(value, "yyyy-MM-dd", CultureInfo.InvariantCulture, DateTimeStyles.None, out DateTime date)) return value;
        int delta = (date.Date - DateTime.Today).Days;
        string label = delta switch { 0 => "今天", 1 => "明天", 2 => "后天", _ => date.ToString("ddd", CultureInfo.GetCultureInfo("zh-CN")) };
        return label + "  " + date.ToString("MM-dd");
    }

    private static string Value(string value) => string.IsNullOrWhiteSpace(value) ? "—" : value;
    private static TextBlock Text(string value, double size, Brush brush, bool bold = false) => new()
    {
        Text = value, FontSize = size, Foreground = brush, TextWrapping = TextWrapping.Wrap,
        FontWeight = bold ? FontWeights.SemiBold : FontWeights.Normal, Margin = new Thickness(0, 3, 0, 0),
    };
}
