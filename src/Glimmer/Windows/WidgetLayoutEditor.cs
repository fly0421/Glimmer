using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

internal sealed record WidgetEditTarget(string Label, Window Window, Action<Rect> Move);

internal sealed class WidgetLayoutEditor : IDisposable
{
    private readonly Func<IReadOnlyList<WidgetEditTarget>> _getTargets;
    private readonly List<(WidgetEditTarget Target, Window Frame)> _frames = new();
    private readonly Window _toolbar;
    private readonly Window _guides;
    private readonly Canvas _guideCanvas = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromMilliseconds(180) };
    private readonly TextBlock _hint;
    private bool _disposed;
    private Window? _dragging;
    private Point _pointerStart;
    private Rect _boundsStart;
    internal Window Toolbar => _toolbar;

    public WidgetLayoutEditor(Func<IReadOnlyList<WidgetEditTarget>> getTargets, UiTheme theme, Action<bool> finish)
    {
        _getTargets = getTargets;
        var p = UiPaletteCatalog.Get(theme);
        Brush B(string hex) => new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
        _guides = BareWindow("挂件对齐参考线");
        _guides.IsHitTestVisible = false; _guides.ShowActivated = false; _guides.Content = _guideCanvas;
        _guides.SourceInitialized += (_, _) =>
        {
            var hwnd = new WindowInteropHelper(_guides).Handle;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE)
                | NativeMethods.WS_EX_TRANSPARENT | NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE);
        };
        var work = SystemParameters.WorkArea;
        _guides.Left = work.Left; _guides.Top = work.Top; _guides.Width = work.Width; _guides.Height = work.Height;
        _guides.Show();
        _toolbar = BareWindow("拾光桌 · 编辑挂件位置"); _toolbar.ShowInTaskbar = true; _toolbar.Width = Math.Min(620, work.Width - 24); _toolbar.SizeToContent = SizeToContent.Height;
        _toolbar.FontFamily = new FontFamily("Microsoft YaHei UI"); _toolbar.Foreground = B(p.Text);
        var body = new StackPanel();
        body.Children.Add(new TextBlock { Text = "编辑挂件位置", FontSize = 16, FontWeight = FontWeights.SemiBold });
        _hint = new TextBlock { Text = "拖动蓝色框移动挂件 · 靠边吸附 · 显示对齐参考线", Margin = new Thickness(0, 5, 0, 8), TextWrapping = TextWrapping.Wrap, Foreground = B(p.SubText), FontSize = 12 };
        body.Children.Add(_hint);
        var buttons = new StackPanel { Orientation = Orientation.Horizontal };
        Button ActionButton(string text, bool save)
        {
            var button = new Button { Content = text, Padding = new Thickness(13, 7, 13, 7), Margin = new Thickness(0, 0, 8, 0), Style = DesktopNoteWindow.NoteButtonStyle(),
                Foreground = B(p.Text), Background = B(p.Chip), BorderBrush = B(p.ChipLine) };
            button.Click += (_, _) => finish(save); return button;
        }
        buttons.Children.Add(ActionButton("完成并锁定", true)); buttons.Children.Add(ActionButton("取消并还原", false)); body.Children.Add(buttons);
        _toolbar.Content = new Border { Child = body, Padding = new Thickness(16), CornerRadius = new CornerRadius(12), Background = B(p.Card), BorderBrush = B(p.Accent), BorderThickness = new Thickness(1) };
        _toolbar.Left = work.Left + Math.Max(12, (work.Width - _toolbar.Width) / 2); _toolbar.Top = work.Top + 16;
        _toolbar.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { finish(false); e.Handled = true; } };
        _toolbar.Closed += (_, _) => { if (!_disposed) finish(true); };
        _toolbar.Show(); _toolbar.Activate();
        _timer.Tick += (_, _) => Synchronize(); _timer.Start(); Synchronize();
    }
    private static Window BareWindow(string title) => new()
    {
        Title = title, WindowStyle = WindowStyle.None, AllowsTransparency = true, Background = Brushes.Transparent,
        ResizeMode = ResizeMode.NoResize, Topmost = true, ShowInTaskbar = false, ShowActivated = false
    };
    private void Synchronize()
    {
        if (_disposed) return;
        var targets = _getTargets().Where(t => t.Window.IsVisible).ToArray();
        foreach (var frame in _frames.Where(f => !targets.Any(t => ReferenceEquals(t.Window, f.Target.Window))).ToArray())
        { frame.Frame.Close(); _frames.Remove(frame); }
        foreach (var target in targets)
        {
            if (_frames.Any(f => ReferenceEquals(f.Target.Window, target.Window))) continue;
            var frame = BareWindow("移动挂件 · " + target.Label);
            frame.Cursor = Cursors.SizeAll;
            var label = new TextBlock { Text = target.Label + " · 拖动移动", Foreground = Brushes.White, Background = new SolidColorBrush(Color.FromArgb(220, 37, 99, 235)),
                Padding = new Thickness(8, 4, 8, 4), HorizontalAlignment = HorizontalAlignment.Left, VerticalAlignment = VerticalAlignment.Top, FontSize = 11 };
            frame.Content = new Border { BorderBrush = Brushes.DodgerBlue, BorderThickness = new Thickness(2), CornerRadius = new CornerRadius(12),
                Background = new SolidColorBrush(Color.FromArgb(28, 59, 130, 246)), Child = label };
            frame.MouseLeftButtonDown += (_, e) => BeginDrag(target, frame, e);
            frame.MouseMove += (_, e) => MoveDrag(target, frame, e);
            frame.MouseLeftButtonUp += (_, e) => EndDrag(frame);
            frame.LostMouseCapture += (_, _) => { if (ReferenceEquals(_dragging, frame)) { _dragging = null; _guideCanvas.Children.Clear(); } };
            frame.PreviewKeyDown += (_, e) => { if (e.Key == Key.Escape) { _toolbar.Activate(); e.Handled = true; } };
            frame.Closed += (_, _) => { if (!_disposed) { _frames.RemoveAll(f => ReferenceEquals(f.Frame, frame)); _toolbar.Activate(); } };
            _frames.Add((target, frame)); SetBounds(frame, Bounds(target.Window)); frame.Show();
        }
        foreach (var frame in _frames) if (!ReferenceEquals(frame.Frame, _dragging)) SetBounds(frame.Frame, Bounds(frame.Target.Window));
        _hint.Text = targets.Length == 0 ? "当前没有可编辑的挂件，请先在设置里启用天气、倒计时或便签。" : "拖动蓝色框移动天气、倒计时或便签 · 靠边吸附 · 显示对齐参考线";
    }
    private static Rect Bounds(Window window) => new(window.Left, window.Top, Math.Max(1, window.ActualWidth), Math.Max(1, window.ActualHeight));
    private static void SetBounds(Window window, Rect bounds) { window.Left = bounds.Left; window.Top = bounds.Top; window.Width = bounds.Width; window.Height = bounds.Height; }
    private static Point Pointer(Window window)
    {
        NativeMethods.GetCursorPos(out POINT point);
        var dpi = VisualTreeHelper.GetDpi(window);
        return new Point(point.X / dpi.DpiScaleX, point.Y / dpi.DpiScaleY);
    }
    private void BeginDrag(WidgetEditTarget target, Window frame, MouseButtonEventArgs e)
    {
        _dragging = frame; _pointerStart = Pointer(frame); _boundsStart = Bounds(target.Window); frame.CaptureMouse(); e.Handled = true;
    }
    private void MoveDrag(WidgetEditTarget target, Window frame, MouseEventArgs e)
    {
        if (!ReferenceEquals(frame, _dragging)) return;
        if (e.LeftButton != MouseButtonState.Pressed) { EndDrag(frame); return; }
        var pointer = Pointer(frame);
        var requested = new Rect(_boundsStart.X + pointer.X - _pointerStart.X, _boundsStart.Y + pointer.Y - _pointerStart.Y, _boundsStart.Width, _boundsStart.Height);
        // Weather and countdown positions are stored relative to the primary work area.
        var work = SystemParameters.WorkArea;
        var result = WidgetAlignment.Snap(requested, work, _frames.Where(f => !ReferenceEquals(f.Frame, frame)).Select(f => Bounds(f.Target.Window)));
        target.Move(result.Bounds); SetBounds(frame, Bounds(target.Window));
        DrawGuides(result, work);
    }
    private void EndDrag(Window frame)
    {
        if (!ReferenceEquals(_dragging, frame)) return;
        _dragging = null; frame.ReleaseMouseCapture(); _guideCanvas.Children.Clear();
    }
    private void DrawGuides(WidgetSnapResult result, Rect work)
    {
        _guideCanvas.Children.Clear();
        Line Guide(double x1, double y1, double x2, double y2) => new() { X1 = x1, Y1 = y1, X2 = x2, Y2 = y2, Stroke = Brushes.DodgerBlue, StrokeThickness = 1, StrokeDashArray = new DoubleCollection { 5, 4 } };
        if (result.GuideX is double x) _guideCanvas.Children.Add(Guide(x - work.Left, 0, x - work.Left, work.Height));
        if (result.GuideY is double y) _guideCanvas.Children.Add(Guide(0, y - work.Top, work.Width, y - work.Top));
    }
    public void Dispose()
    {
        if (_disposed) return; _disposed = true; _timer.Stop();
        foreach (var frame in _frames) { frame.Frame.ReleaseMouseCapture(); frame.Frame.Close(); }
        _frames.Clear(); _guides.Close(); _toolbar.Close();
    }
}
