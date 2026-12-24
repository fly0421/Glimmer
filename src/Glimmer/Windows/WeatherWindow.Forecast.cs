using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Glimmer.Interop;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class WeatherWindow
{
    private readonly DispatcherTimer _forecastHoverTimer = new(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(120) };
    private WeatherReport? _forecastReport;
    private WeatherForecastWindow? _forecastWindow;
    private DateTime _hoverSinceUtc;
    private DateTime _leftForecastUtc;
    private bool _forecastHoverEnabled = true;

    public void SetForecastHoverEnabled(bool enabled)
    {
        _forecastHoverEnabled = enabled;
        if (enabled && IsVisible) _forecastHoverTimer.Start();
        else { _forecastHoverTimer.Stop(); HideForecast(); }
    }

    private void InitializeForecastHover()
    {
        _forecastHoverTimer.Tick += (_, _) => UpdateForecastHover();
        IsVisibleChanged += (_, _) =>
        {
            if (IsVisible && _forecastHoverEnabled) _forecastHoverTimer.Start();
            else { _forecastHoverTimer.Stop(); HideForecast(); }
        };
        Closed += (_, _) => { _forecastHoverTimer.Stop(); _forecastWindow?.Close(); _forecastWindow = null; };
    }

    private void SetForecastReport(WeatherReport report)
    {
        _forecastReport = report;
        _forecastWindow?.SetReport(report);
    }

    private void RefreshForecastAppearance()
    {
        if (_forecastWindow == null || _forecastReport == null) return;
        _forecastWindow.SetAppearance(Card.Background, Card.BorderBrush, CityText.Foreground, DetailText.Foreground, TempText.Foreground);
        _forecastWindow.SetReport(_forecastReport);
    }

    private void UpdateForecastHover()
    {
        if (!_forecastHoverEnabled || !IsVisible || _forecastReport == null || _draggingTaskbar ||
            !NativeMethods.GetCursorPos(out POINT point))
        {
            HideForecast();
            return;
        }

        bool overForecast = _forecastWindow?.IsVisible == true && Contains(new WindowInteropHelper(_forecastWindow).Handle, point);
        if (!_onTaskbar && !IsDesktopAt(point))
        {
            HideForecast();
            return;
        }

        bool overCard = Contains(_hwnd, point);
        if (overCard && _onTaskbar)
            overCard = NativeMethods.GetAncestor(NativeMethods.WindowFromPoint(point), 2) == _hwnd;
        if (!overCard && !overForecast)
        {
            if (_leftForecastUtc == default) _leftForecastUtc = DateTime.UtcNow;
            if (DateTime.UtcNow - _leftForecastUtc >= TimeSpan.FromMilliseconds(300)) HideForecast();
            return;
        }
        _leftForecastUtc = default;
        if (_hoverSinceUtc == default) _hoverSinceUtc = DateTime.UtcNow;
        if (!overCard || DateTime.UtcNow - _hoverSinceUtc < TimeSpan.FromMilliseconds(450)) return;
        if (_forecastWindow == null)
        {
            _forecastWindow = new WeatherForecastWindow(_onTaskbar) { Owner = this, Topmost = _onTaskbar };
            RefreshForecastAppearance();
        }
        if (!_forecastWindow.IsVisible) _forecastWindow.Show();
        PositionForecast();
    }

    private bool IsDesktopAt(POINT point)
    {
        IntPtr target = NativeMethods.WindowFromPoint(point);
        if (target == _hwnd || (_forecastWindow != null && target == new WindowInteropHelper(_forecastWindow).Handle)) return true;
        IntPtr root = NativeMethods.GetAncestor(target, 2); // GA_ROOT
        string name = NativeMethods.GetWindowClass(root);
        return name is "Progman" or "WorkerW";
    }

    private static bool Contains(IntPtr hwnd, POINT point) => hwnd != IntPtr.Zero
        && NativeMethods.GetWindowRect(hwnd, out RECT bounds) && point.X >= bounds.Left && point.X < bounds.Right
        && point.Y >= bounds.Top && point.Y < bounds.Bottom;

    private void HideForecast()
    {
        _hoverSinceUtc = default;
        _leftForecastUtc = default;
        _forecastWindow?.Hide();
    }

    private void PositionForecast()
    {
        if (_forecastWindow == null || !NativeMethods.GetWindowRect(_hwnd, out RECT card)) return;
        IntPtr popup = new WindowInteropHelper(_forecastWindow).Handle;
        if (!NativeMethods.GetWindowRect(popup, out RECT details)) return;
        var monitor = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (!NativeMethods.GetMonitorInfo(NativeMethods.MonitorFromWindow(_hwnd, 2), ref monitor)) return;
        RECT work = monitor.rcWork;
        int x = card.Left, y = card.Bottom + 6;
        if (y + details.Height > work.Bottom) y = card.Top - details.Height - 6;
        x = Math.Clamp(x, work.Left + 6, Math.Max(work.Left + 6, work.Right - details.Width - 6));
        y = Math.Clamp(y, work.Top + 6, Math.Max(work.Top + 6, work.Bottom - details.Height - 6));
        NativeMethods.SetWindowPos(popup, IntPtr.Zero, x, y, 0, 0,
            NativeMethods.SWP_NOZORDER | NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_NOSIZE);
    }
}
