using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using System.Windows.Threading;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class WeatherWindow
{
    private readonly bool _onTaskbar;
    private readonly TextBlock? _taskbarTemperature;
    private (WeatherSkin Skin, double Opacity)? _appearance;
    private Rect _taskbarBounds;
    private double _taskbarRequestedScale;
    private bool _draggingTaskbar;
    private bool _taskbarDragMoved;
    private bool _taskbarIsHorizontal;
    private double _taskbarDragStart;
    private double _taskbarDragStartOffset;
    private double _taskbarDragOffset;
    private readonly DispatcherTimer _taskbarDragTimer = new(DispatcherPriority.Input)
    {
        Interval = TimeSpan.FromMilliseconds(16),
    };

    internal event Action<double>? TaskbarOffsetChanged;
    internal bool IsDraggingTaskbar => _draggingTaskbar;

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    private static extern IntPtr FindWindow(string className, string? title);

    internal static bool TryGetTaskbar(out Rect taskbar)
    {
        taskbar = Rect.Empty;
        IntPtr handle = FindWindow("Shell_TrayWnd", null);
        if (handle == IntPtr.Zero || !NativeMethods.GetWindowRect(handle, out RECT bounds)) return false;
        int width = bounds.Right - bounds.Left;
        int height = bounds.Bottom - bounds.Top;
        if (width <= 0 || height <= 0) return false;
        taskbar = new Rect(bounds.Left, bounds.Top, width, height);
        return true;
    }

    internal void SetTaskbarReport(WeatherReport report)
    {
        if (ReferenceEquals(_forecastReport, report)) return;
        if (_taskbarTemperature != null)
            _taskbarTemperature.Text = Temperature(report.Now.Temp);
        SetForecastReport(report);
    }

    private void InitializeTaskbarDrag()
    {
        Card.Cursor = Cursors.SizeAll;
        Card.MouseLeftButtonDown += StartTaskbarDrag;
        _taskbarDragTimer.Tick += (_, _) =>
        {
            MoveTaskbarDrag();
            if ((NativeMethods.GetAsyncKeyState(NativeMethods.VK_LBUTTON) & 0x8000) == 0)
                FinishTaskbarDrag(save: true);
        };
        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) FinishTaskbarDrag(save: false);
        };
        Closed += (_, _) => _taskbarDragTimer.Stop();
    }

    private void StartTaskbarDrag(object sender, MouseButtonEventArgs e)
    {
        if (!NativeMethods.GetCursorPos(out POINT point) ||
            !NativeMethods.GetWindowRect(_hwnd, out RECT window)) return;

        var dpi = VisualTreeHelper.GetDpi(this);
        _taskbarDragStart = _taskbarIsHorizontal ? point.X / dpi.DpiScaleX : point.Y / dpi.DpiScaleY;
        _taskbarDragStartOffset = _taskbarIsHorizontal
            ? (_taskbarBounds.Right - window.Right) / dpi.DpiScaleX
            : (_taskbarBounds.Bottom - window.Bottom) / dpi.DpiScaleY;
        _taskbarDragOffset = _taskbarDragStartOffset;
        _taskbarDragMoved = false;
        _draggingTaskbar = true;
        Card.CaptureMouse();
        _taskbarDragTimer.Start();
        HideForecast();
        e.Handled = true;
    }

    private void MoveTaskbarDrag()
    {
        if (!_draggingTaskbar || !NativeMethods.GetCursorPos(out POINT point) ||
            !NativeMethods.GetWindowRect(_hwnd, out RECT window)) return;

        var dpi = VisualTreeHelper.GetDpi(this);
        double position = _taskbarIsHorizontal ? point.X / dpi.DpiScaleX : point.Y / dpi.DpiScaleY;
        double delta = position - _taskbarDragStart;
        if (!_taskbarDragMoved && Math.Abs(delta) < 4) return;

        double travel = _taskbarIsHorizontal
            ? (_taskbarBounds.Width - window.Width) / dpi.DpiScaleX
            : (_taskbarBounds.Height - window.Height) / dpi.DpiScaleY;
        _taskbarDragOffset = Math.Clamp(_taskbarDragStartOffset - delta, 0, Math.Clamp(travel, 0, 2000));
        _taskbarDragMoved = true;
        PlaceOnTaskbar(_taskbarBounds, _taskbarDragOffset, _taskbarRequestedScale, raise: false);
    }

    private void FinishTaskbarDrag(bool save)
    {
        if (!_draggingTaskbar) return;
        _draggingTaskbar = false;
        _taskbarDragTimer.Stop();
        if (Card.IsMouseCaptured) Card.ReleaseMouseCapture();
        if (save && _taskbarDragMoved) TaskbarOffsetChanged?.Invoke(_taskbarDragOffset);
    }

    internal void PlaceOnTaskbar(Rect taskbar, double offsetFromRight, double requestedScale, bool raise)
    {
        var dpi = VisualTreeHelper.GetDpi(this);
        var screen = new Rect(0, 0, SystemParameters.PrimaryScreenWidth * dpi.DpiScaleX,
            SystemParameters.PrimaryScreenHeight * dpi.DpiScaleY);
        taskbar.Intersect(screen);
        bool horizontal = taskbar.Width >= taskbar.Height;
        if (taskbar.IsEmpty || Math.Min(taskbar.Width, taskbar.Height) < 12)
        {
            Hide();
            return;
        }
        var unlimited = new Size(double.PositiveInfinity, double.PositiveInfinity);
        Card.Measure(unlimited);
        double naturalWidth = Card.DesiredSize.Width / _scale;
        double naturalHeight = Card.DesiredSize.Height / _scale;
        if (naturalWidth <= 0.01 || naturalHeight <= 0.01)
        {
            Hide();
            return;
        }
        double fit = Math.Min(taskbar.Width / naturalWidth, taskbar.Height / naturalHeight);
        ApplyScale(Math.Min(requestedScale, fit));
        Card.Measure(unlimited);
        double contentWidth = Card.DesiredSize.Width;
        double contentHeight = Card.DesiredSize.Height;
        Width = contentWidth;
        Height = contentHeight;
        double width = contentWidth * dpi.DpiScaleX;
        double height = contentHeight * dpi.DpiScaleY;
        if (width > taskbar.Width + 0.01 || height > taskbar.Height + 0.01)
        {
            Hide();
            return;
        }

        double x = horizontal
            ? Math.Max(taskbar.Left, taskbar.Right - width - offsetFromRight * dpi.DpiScaleX)
            : taskbar.Left + Math.Max(0, (taskbar.Width - width) / 2);
        double y = horizontal
            ? taskbar.Top + Math.Max(0, (taskbar.Height - height) / 2)
            : Math.Max(taskbar.Top, taskbar.Bottom - height - offsetFromRight * dpi.DpiScaleY);

        _taskbarBounds = taskbar;
        _taskbarIsHorizontal = horizontal;
        _taskbarRequestedScale = requestedScale;
        Left = x / dpi.DpiScaleX;
        Top = y / dpi.DpiScaleY;
        if (!IsVisible) Show();
        if (raise && _hwnd != IntPtr.Zero)
            NativeMethods.SetWindowPos(_hwnd, NativeMethods.HWND_TOPMOST, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }
}
