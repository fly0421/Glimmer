using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using Glimmer.Interop;
using Glimmer.Models;

namespace Glimmer.Windows;

/// <summary>
/// 桌面倒计时 / 纪念日挂件:无边框、点击穿透、不抢焦点,显示在桌面层上方。
/// </summary>
public partial class CountdownWindow : Window
{
    private double _fractionX = 0.05;
    private double _fractionY = 0.08;
    private double _scale = 1.0;
    private IntPtr _hwnd;
    private bool _past;
    private Brush _titleBrush = Brushes.LightGray;
    private Brush _valueBrush = Brushes.Gold;
    private Brush _unitBrush = Brushes.Gold;
    private Brush _detailBrush = Brushes.Gray;

    public CountdownWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
        ApplyAppearance(WeatherSkin.Dark, 0.9);
        DesktopWidgetStacking.Register(this);
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);
        exStyle |= NativeMethods.WS_EX_TRANSPARENT
                   | NativeMethods.WS_EX_TOOLWINDOW
                   | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
        SendToBottom();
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

    public void SetContent(string title, string value, string unit, string detail, bool past)
    {
        TitleText.Text = title;
        ValueText.Text = value;
        UnitText.Text = unit;
        DetailText.Text = detail;
        _past = past;
        ApplyTextColors();

        UpdateLayout();
        ApplyPosition(_fractionX, _fractionY);
    }

    /// <summary>切换挂件外观主题(复用天气浮窗的 10 套配色)。</summary>
    public void ApplyAppearance(WeatherSkin skin, double opacity)
    {
        Card.Opacity = Math.Clamp(opacity, 0.2, 1.0);

        Brush background;
        Brush border;
        Brush title;
        Brush value;
        Brush unit;
        Brush detail;
        bool shadowText = false;

        switch (skin)
        {
            case WeatherSkin.Light:
                background = Brush("#E6FFFFFF");
                border = Brush("#55E0B45A");
                title = Brush("#FF5B6475");
                value = Brush("#FFB7791F");
                unit = Brush("#FF9A6A20");
                detail = Brush("#FF667085");
                break;

            case WeatherSkin.Neon:
                background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 10, 18),
                    Color.FromArgb(0xE6, 26, 15, 46), 45);
                border = Brush("#CC2EE6C5");
                title = Brush("#FFB8A6FF");
                value = Brush("#FF2EE6C5");
                unit = Brush("#FF7CD8D0");
                detail = Brush("#FF7CD8D0");
                break;

            case WeatherSkin.Warm:
                background = Brush("#E62A1D16");
                border = Brush("#66FFB86B");
                title = Brush("#FFD8BFA8");
                value = Brush("#FFFFB866");
                unit = Brush("#FFFFD39A");
                detail = Brush("#FFB99C84");
                break;

            case WeatherSkin.Minimal:
                background = Brushes.Transparent;
                border = Brushes.Transparent;
                title = Brush("#FFFFFFFF");
                value = Brush("#FFFFFFFF");
                unit = Brush("#FFE2E8F5");
                detail = Brush("#FFD6DEEC");
                shadowText = true;
                break;

            case WeatherSkin.Aurora:
                background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 31, 28),
                    Color.FromArgb(0xE6, 18, 46, 42), 45);
                border = Brush("#662EE6C5");
                title = Brush("#FFA8D8CE");
                value = Brush("#FF2EE6C5");
                unit = Brush("#FF9CE8D8");
                detail = Brush("#FF86BDB4");
                break;

            case WeatherSkin.Sakura:
                background = Brush("#E6FFF5F8");
                border = Brush("#66F0A6C0");
                title = Brush("#FF9A6478");
                value = Brush("#FFE85D9E");
                unit = Brush("#FFD96A9E");
                detail = Brush("#FF8C6A7B");
                break;

            case WeatherSkin.Ocean:
                background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 34, 51),
                    Color.FromArgb(0xE6, 15, 53, 80), 45);
                border = Brush("#664FC3F7");
                title = Brush("#FFB3D9F5");
                value = Brush("#FF4FC3F7");
                unit = Brush("#FF9BD8F5");
                detail = Brush("#FF8FB8D8");
                break;

            case WeatherSkin.Cyber:
                background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 10, 10, 18),
                    Color.FromArgb(0xE6, 36, 10, 46), 45);
                border = Brush("#66FF3DCB");
                title = Brush("#FFC9A8FF");
                value = Brush("#FFFF3DCB");
                unit = Brush("#FFFF8ADF");
                detail = Brush("#FFB98FD8");
                break;

            case WeatherSkin.Starry:
                background = new LinearGradientBrush(
                    Color.FromArgb(0xE6, 8, 13, 26),
                    Color.FromArgb(0xE6, 26, 33, 64), 45);
                border = Brush("#66FFD166");
                title = Brush("#FFC3CBE8");
                value = Brush("#FFFFD166");
                unit = Brush("#FFFFE6A8");
                detail = Brush("#FF9AA6C9");
                break;

            default:
                background = Brush("#CC0F1115");
                border = Brush("#55FFD166");
                title = Brush("#FFB8C4DA");
                value = Brush("#FFFFD166");
                unit = Brush("#FFFFE6A8");
                detail = Brush("#FF8B93A7");
                break;
        }

        Card.Background = background;
        Card.BorderBrush = border;
        _titleBrush = title;
        _valueBrush = value;
        _unitBrush = unit;
        _detailBrush = detail;
        TitleText.Foreground = title;
        DetailText.Foreground = detail;
        ApplyTextColors();

        TextBlock[] texts = { TitleText, ValueText, UnitText, DetailText };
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
    }

    private void ApplyTextColors()
    {
        ValueText.Foreground = _past ? _titleBrush : _valueBrush;
        UnitText.Foreground = _past ? _detailBrush : _unitBrush;
    }

    private static SolidColorBrush Brush(string hex) =>
        new((Color)ColorConverter.ConvertFromString(hex));

    public void ApplyScale(double scale)
    {
        scale = Math.Clamp(scale, 0.6, 2.2);
        if (Math.Abs(scale - _scale) < 0.001) return;

        _scale = scale;
        CardScale.ScaleX = scale;
        CardScale.ScaleY = scale;
        UpdateLayout();
    }

    public void ApplyOpacity(double opacity)
    {
        Card.Opacity = Math.Clamp(opacity, 0.2, 1.0);
    }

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
