using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

/// <summary>
/// 桌面天气浮窗:无边框、点击穿透、不抢焦点,显示在桌面图标上方、普通窗口下方。
/// </summary>
public partial class WeatherWindow : Window
{
    private const int WM_GETMINMAXINFO = 0x0024;

    [StructLayout(LayoutKind.Sequential)]
    private struct MINMAXINFO
    {
        public POINT Reserved;
        public POINT MaxSize;
        public POINT MaxPosition;
        public POINT MinTrackSize;
        public POINT MaxTrackSize;
    }

    private double _fractionX = 0.72;
    private double _fractionY = 0.10;
    private double _scale = 1.0;
    private IntPtr _hwnd;

    public WeatherWindow() : this(onTaskbar: false) { }

    internal WeatherWindow(bool onTaskbar)
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        _onTaskbar = onTaskbar;
        if (onTaskbar)
        {
            StandardWeather.Visibility = Visibility.Collapsed;
            _taskbarTemperature = WeatherText("", 14, TempText, bold: true);
            AlternateWeather.Content = _taskbarTemperature;
            AlternateWeather.Visibility = Visibility.Visible;
            Card.Padding = new Thickness(8, 2, 8, 2);
            Card.CornerRadius = new CornerRadius(8);
            // 任务栏卡片只有温度文本,不能沿用 WPF 窗口的系统最小尺寸(如 140x39),
            // 改为手动按内容测量结果设置宽高。
            SizeToContent = SizeToContent.Manual;
            InitializeTaskbarDrag();
        }
        InitializeForecastHover();
        if (!onTaskbar) DesktopWidgetStacking.Register(this);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
        if (!_onTaskbar) exStyle |= NativeMethods.WS_EX_TRANSPARENT;
        NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);

        if (_onTaskbar)
        {
            // 任务栏天气只显示温度,内容宽度远小于系统默认的最小窗口宽度
            // (SM_CXMINTRACK/SM_CYMINTRACK,常见为 140x39),不放开限制会被撑得很宽。
            HwndSource.FromHwnd(_hwnd)?.AddHook(TaskbarWndProc);
        }
        else
        {
            SendToBottom();
        }
    }

    private IntPtr TaskbarWndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO && _onTaskbar)
        {
            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            info.MinTrackSize = new POINT { X = 1, Y = 1 };
            Marshal.StructureToPtr(info, lParam, false);
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>压到普通窗口的最底层,避免浮在正在使用的应用上面。</summary>
    public void SendToBottom()
    {
        if (_hwnd == IntPtr.Zero) return;

        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_BOTTOM,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void SetReport(WeatherReport report, WeatherWidgetLayout layout)
    {
        bool rebuild = !ReferenceEquals(_forecastReport, report) || _widgetLayout != layout;
        if (!rebuild) return;

        if (!ReferenceEquals(_forecastReport, report)) SetForecastReport(report);
        _widgetLayout = layout;
        CityText.Text = report.Now.City;
        ConditionText.Text = report.Now.Text;
        TempText.Text = $"{report.Now.Temp}°";
        DetailText.Text =
            $"体感 {report.Now.FeelsLike}° · {report.Now.WindDir} {report.Now.WindScale} 级 · 湿度 {report.Now.Humidity}%";

        UpdateWidgetLayout(report, layout);
        UpdateLayout();
    }

    /// <summary>整体缩放天气卡片 0.6-2.5 倍。</summary>
    public void ApplyScale(double scale)
    {
        scale = Math.Clamp(scale, 0.6, 2.5);
        if (Math.Abs(scale - _scale) < 0.001) return;

        _scale = scale;
        CardScale.ScaleX = scale;
        CardScale.ScaleY = scale;
        UpdateLayout();
    }

    public void ApplyAppearance(WeatherSkin skin, double opacity)
    {
        if (_appearance == (skin, opacity)) return;
        _appearance = (skin, opacity);
        Card.Opacity = Math.Clamp(opacity, 0.2, 1.0);

        bool shadowText = false;

        switch (skin)
        {
            case WeatherSkin.Light:
                Card.Background = Brush("#E6FFFFFF");
                Card.BorderBrush = Brush("#5599A3B0");
                CityText.Foreground = Brush("#FF1A1F2B");
                ConditionText.Foreground = Brush("#FF5B6475");
                TempText.Foreground = Brush("#FF2563EB");
                DetailText.Foreground = Brush("#FF667085");
                break;

            case WeatherSkin.Neon:
                Card.Background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 10, 18),
                    Color.FromArgb(0xE6, 26, 15, 46), 45);
                Card.BorderBrush = Brush("#CC2EE6C5");
                CityText.Foreground = Brush("#FFFFFFFF");
                ConditionText.Foreground = Brush("#FFB8A6FF");
                TempText.Foreground = Brush("#FF2EE6C5");
                DetailText.Foreground = Brush("#FF7CD8D0");
                break;

            case WeatherSkin.Warm:
                Card.Background = Brush("#E62A1D16");
                Card.BorderBrush = Brush("#66FFB86B");
                CityText.Foreground = Brush("#FFF4E8DE");
                ConditionText.Foreground = Brush("#FFD8BFA8");
                TempText.Foreground = Brush("#FFFFB866");
                DetailText.Foreground = Brush("#FFB99C84");
                break;

            case WeatherSkin.Minimal:
                Card.Background = Brushes.Transparent;
                Card.BorderBrush = Brushes.Transparent;
                CityText.Foreground = Brush("#FFFFFFFF");
                ConditionText.Foreground = Brush("#FFE2E8F5");
                TempText.Foreground = Brush("#FF8FD0FF");
                DetailText.Foreground = Brush("#FFD6DEEC");
                shadowText = true;
                break;

            case WeatherSkin.Aurora:
                Card.Background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 31, 28),
                    Color.FromArgb(0xE6, 18, 46, 42), 45);
                Card.BorderBrush = Brush("#662EE6C5");
                CityText.Foreground = Brush("#FFF0FFFB");
                ConditionText.Foreground = Brush("#FFA8D8CE");
                TempText.Foreground = Brush("#FF2EE6C5");
                DetailText.Foreground = Brush("#FF86BDB4");
                break;

            case WeatherSkin.Sakura:
                Card.Background = Brush("#E6FFF5F8");
                Card.BorderBrush = Brush("#66F0A6C0");
                CityText.Foreground = Brush("#FF4A2B38");
                ConditionText.Foreground = Brush("#FF9A6478");
                TempText.Foreground = Brush("#FFE85D9E");
                DetailText.Foreground = Brush("#FF8C6A7B");
                break;

            case WeatherSkin.Ocean:
                Card.Background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 34, 51),
                    Color.FromArgb(0xE6, 15, 53, 80), 45);
                Card.BorderBrush = Brush("#664FC3F7");
                CityText.Foreground = Brush("#FFFFFFFF");
                ConditionText.Foreground = Brush("#FFB3D9F5");
                TempText.Foreground = Brush("#FF4FC3F7");
                DetailText.Foreground = Brush("#FF8FB8D8");
                break;

            case WeatherSkin.Cyber:
                Card.Background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 10, 18),
                    Color.FromArgb(0xE6, 36, 10, 46), 45);
                Card.BorderBrush = Brush("#66FF3DCB");
                CityText.Foreground = Brush("#FFF6EAFF");
                ConditionText.Foreground = Brush("#FFC9A8FF");
                TempText.Foreground = Brush("#FFFF3DCB");
                DetailText.Foreground = Brush("#FFB98FD8");
                break;

            case WeatherSkin.Starry:
                Card.Background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 8, 13, 26),
                    Color.FromArgb(0xE6, 26, 33, 64), 45);
                Card.BorderBrush = Brush("#66FFD166");
                CityText.Foreground = Brush("#FFF5F7FF");
                ConditionText.Foreground = Brush("#FFC3CBE8");
                TempText.Foreground = Brush("#FFFFD166");
                DetailText.Foreground = Brush("#FF9AA6C9");
                break;

            case WeatherSkin.Mint:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F2FFFFFF"), (Color)ColorConverter.ConvertFromString("#F2E5F3EC"), 35);
                Card.BorderBrush = Brush("#C6E2D7");
                CityText.Foreground = Brush("#173E35");
                ConditionText.Foreground = Brush("#51796E");
                TempText.Foreground = Brush("#147D68");
                DetailText.Foreground = Brush("#51796E");
                break;

            case WeatherSkin.Peach:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F2FFFCFA"), (Color)ColorConverter.ConvertFromString("#F2FBEAE1"), 35);
                Card.BorderBrush = Brush("#EBCBBC");
                CityText.Foreground = Brush("#4D3029");
                ConditionText.Foreground = Brush("#89675E");
                TempText.Foreground = Brush("#B84F36");
                DetailText.Foreground = Brush("#89675E");
                break;

            case WeatherSkin.RoseGold:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F22D2029"), (Color)ColorConverter.ConvertFromString("#F2281C24"), 35);
                Card.BorderBrush = Brush("#634552");
                CityText.Foreground = Brush("#F8E9E9");
                ConditionText.Foreground = Brush("#C0A0AC");
                TempText.Foreground = Brush("#EAB89D");
                DetailText.Foreground = Brush("#C0A0AC");
                break;

            case WeatherSkin.IceBlue:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F2FFFFFF"), (Color)ColorConverter.ConvertFromString("#F2E3F0F9"), 35);
                Card.BorderBrush = Brush("#C4DCEB");
                CityText.Foreground = Brush("#203B52");
                ConditionText.Foreground = Brush("#56758D");
                TempText.Foreground = Brush("#176BA1");
                DetailText.Foreground = Brush("#56758D");
                break;

            case WeatherSkin.Grape:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F2271C39"), (Color)ColorConverter.ConvertFromString("#F221182F"), 35);
                Card.BorderBrush = Brush("#574066");
                CityText.Foreground = Brush("#F1E8FF");
                ConditionText.Foreground = Brush("#B2A0C8");
                TempText.Foreground = Brush("#C4A0FF");
                DetailText.Foreground = Brush("#B2A0C8");
                break;

            case WeatherSkin.Sand:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F2FFFEF8"), (Color)ColorConverter.ConvertFromString("#F2F3EDD9"), 35);
                Card.BorderBrush = Brush("#DFD2AF");
                CityText.Foreground = Brush("#403824");
                ConditionText.Foreground = Brush("#807353");
                TempText.Foreground = Brush("#96702C");
                DetailText.Foreground = Brush("#807353");
                break;

            case WeatherSkin.Slate:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F222252B"), (Color)ColorConverter.ConvertFromString("#F21D2025"), 35);
                Card.BorderBrush = Brush("#464D59");
                CityText.Foreground = Brush("#EBEDF1");
                ConditionText.Foreground = Brush("#A1A7B3");
                TempText.Foreground = Brush("#B5C5E0");
                DetailText.Foreground = Brush("#A1A7B3");
                break;

            case WeatherSkin.Crimson:
                Card.Background = new LinearGradientBrush((Color)ColorConverter.ConvertFromString("#F22D1721"), (Color)ColorConverter.ConvertFromString("#F227131D"), 35);
                Card.BorderBrush = Brush("#65384B");
                CityText.Foreground = Brush("#FFE8EE");
                ConditionText.Foreground = Brush("#C39AA9");
                TempText.Foreground = Brush("#FF809D");
                DetailText.Foreground = Brush("#C39AA9");
                break;

            case WeatherSkin.MistWhite:
                Card.Background = Brush("#EAF8F7F4");
                Card.BorderBrush = Brush("#70898580");
                CityText.Foreground = Brush("#30353C");
                ConditionText.Foreground = Brush("#555B63");
                TempText.Foreground = Brush("#344B61");
                DetailText.Foreground = Brush("#555B63");
                break;

            case WeatherSkin.CharcoalGlass:
                Card.Background = Brush("#D52A2D31");
                Card.BorderBrush = Brush("#65B8BEC5");
                CityText.Foreground = Brush("#F2F3F4");
                ConditionText.Foreground = Brush("#C4C9CF");
                TempText.Foreground = Brush("#F2F3F4");
                DetailText.Foreground = Brush("#C4C9CF");
                break;

            case WeatherSkin.MoonlightBlue:
                Card.Background = Brush("#EE233346");
                Card.BorderBrush = Brush("#7797BAD8");
                CityText.Foreground = Brush("#E9F3FC");
                ConditionText.Foreground = Brush("#B5C8DA");
                TempText.Foreground = Brush("#ADE0FF");
                DetailText.Foreground = Brush("#B5C8DA");
                break;

            default:
                Card.Background = Brush("#CC0F1115");
                Card.BorderBrush = Brush("#553A4355");
                CityText.Foreground = Brush("#FFFFFFFF");
                ConditionText.Foreground = Brush("#FFB8C4DA");
                TempText.Foreground = Brush("#FF6EA8FE");
                DetailText.Foreground = Brush("#FF8B93A7");
                break;
        }

        TextBlock[] texts = { CityText, ConditionText, TempText, DetailText };
        foreach (TextBlock text in texts)
        {
            text.Effect = shadowText
                ? new DropShadowEffect
                {
                    Color = Colors.Black,
                    BlurRadius = 6,
                    ShadowDepth = 0,
                    Opacity = 0.9,
                }
                : null;
        }
        RefreshForecastAppearance();
    }

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    public void ApplyPosition(double x, double y)
    {
        _fractionX = Math.Clamp(x, 0.0, 1.0);
        _fractionY = Math.Clamp(y, 0.0, 1.0);

        Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = ActualWidth > 0 ? ActualWidth : DesiredSize.Width;
        double height = ActualHeight > 0 ? ActualHeight : DesiredSize.Height;

        Rect work = SystemParameters.WorkArea;
        Left = work.Left + _fractionX * Math.Max(0, work.Width - width);
        Top = work.Top + _fractionY * Math.Max(0, work.Height - height);
    }
}
