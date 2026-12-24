using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Media.Effects;
using System.Windows.Threading;
using Glimmer.Engine;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

/// <summary>
/// 置顶的系统监控小条,覆盖在任务栏托盘左侧。
/// 支持点击清理内存、悬停查看曲线、右键菜单、拖动调整位置。
/// </summary>
public partial class SystemMonitorWindow : Window
{
    private const int HistoryCapacity = 60;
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

    private IntPtr _hwnd;
    private NativeMethods.WinEventProc? _foregroundHook;
    private IntPtr _foregroundHookHandle;
    private readonly DispatcherTimer _topmostTimer;
    private readonly DispatcherTimer _resultTimer;
    private SystemMonitorSkin _skin = (SystemMonitorSkin)(-1);
    private double _scale = 1.0;
    private double _lastOffset = 240;

    private readonly List<double> _cpuHistory = new();
    private readonly List<double> _memHistory = new();
    private double _lastCpu;
    private double _lastMem;
    private MonitorGraphWindow? _graphWindow;
    private bool _hovering;
    private bool _historyEnabled;


    private bool _dragging;
    private bool _dragMoved;
    private Point _dragStart;
    private double _dragStartLeft;

    /// <summary>点击监控小条时触发(用于执行内存清理)。</summary>
    public event Action? CleanupRequested;

    /// <summary>右键时打开与托盘图标完全相同的菜单。</summary>
    public event Action? ContextMenuRequested;
    public Func<bool>? IsSharedContextMenuOpen { get; set; }

    /// <summary>拖动小条后新的"距右侧"偏移。</summary>
    public event Action<double>? OffsetChanged;

    public SystemMonitorWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;

        // 任务栏小条内容尺寸可能小于系统默认最小窗口尺寸(如 140x39),
        // 改为手动按内容测量结果设置宽高,避免出现多余空白。
        SizeToContent = SizeToContent.Manual;

        Pill.MouseLeftButtonDown += OnPillMouseLeftButtonDown;
        Pill.MouseMove += OnPillMouseMove;
        Pill.MouseLeftButtonUp += OnPillMouseLeftButtonUp;
        Pill.LostMouseCapture += (_, _) =>
        {
            if (_dragging)
            {
                _dragging = false;
                _dragMoved = false;
            }
        };

        Pill.MouseEnter += (_, _) => ShowGraph();
        Pill.MouseLeave += (_, _) => HideGraph();
        Pill.MouseRightButtonUp += (_, e) =>
        {
            HideGraph();
            ContextMenuRequested?.Invoke();
            e.Handled = true;
        };

        IsVisibleChanged += (_, _) =>
        {
            if (!IsVisible) HideGraph();
        };

        // 任务栏激活后会把自身提到置顶窗口的上方。定时轻量地重新置顶,
        // 保证小条在任务栏区域的任何点击后都能立刻回到最上层。
        _topmostTimer = new DispatcherTimer { Interval = TimeSpan.FromMilliseconds(100) };
        _topmostTimer.Tick += (_, _) => EnsureTopmost();

        // 清理结果展示几秒后自动恢复 CPU/内存显示。
        _resultTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(8) };
        _resultTimer.Tick += (_, _) => RestoreNormal();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);
        // 需要接收点击来执行内存清理,因此不再设置 WS_EX_TRANSPARENT。
        exStyle |= NativeMethods.WS_EX_TOOLWINDOW
                   | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);

        // 放宽系统最小窗口尺寸限制,让监控小条可以紧贴内容大小。
        HwndSource.FromHwnd(_hwnd)?.AddHook(WndProc);

        // 任务栏本身也是 Topmost,点击任务栏会把它抬到我们上面。
        // 监听前台窗口变化,一旦有窗口(尤其是任务栏)被激活就把小条重新抬到最上层。
        _foregroundHook = OnForegroundChanged;
        _foregroundHookHandle = NativeMethods.SetWinEventHook(
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            NativeMethods.EVENT_SYSTEM_FOREGROUND,
            IntPtr.Zero,
            _foregroundHook,
            0,
            0,
            NativeMethods.WINEVENT_OUTOFCONTEXT | NativeMethods.WINEVENT_SKIPOWNPROCESS);

        _topmostTimer.Start();

        Closed += (_, _) =>
        {
            _topmostTimer.Stop();
            _resultTimer.Stop();

            _graphWindow?.Close();
            _graphWindow = null;

            if (_foregroundHookHandle != IntPtr.Zero)
            {
                NativeMethods.UnhookWinEvent(_foregroundHookHandle);
                _foregroundHookHandle = IntPtr.Zero;
            }

            _foregroundHook = null;
            _hwnd = IntPtr.Zero;
        };
    }

    private void OnForegroundChanged(IntPtr hook, uint eventType, IntPtr hwnd,
        int idObject, int idChild, uint thread, uint time)
    {
        EnsureTopmost();
    }

    private IntPtr WndProc(IntPtr hwnd, int msg, IntPtr wParam, IntPtr lParam, ref bool handled)
    {
        if (msg == WM_GETMINMAXINFO)
        {
            var info = Marshal.PtrToStructure<MINMAXINFO>(lParam);
            info.MinTrackSize = new POINT { X = 1, Y = 1 };
            Marshal.StructureToPtr(info, lParam, false);
            handled = true;
        }

        return IntPtr.Zero;
    }

    /// <summary>重新置顶,避免被任务栏或其他置顶窗口压住。</summary>
    public void EnsureTopmost()
    {
        if (_hwnd == IntPtr.Zero) return;
        // Do not raise the monitor over its shared native menu or its submenus.
        if (IsSharedContextMenuOpen?.Invoke() == true) return;

        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_TOPMOST,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void SetValues(double cpuPercent, double memoryPercent, double usedGb, double totalGb)
    {
        double cpu = Math.Clamp(cpuPercent, 0.0, 100.0);
        double mem = Math.Clamp(memoryPercent, 0.0, 100.0);
        _lastCpu = cpu;
        _lastMem = mem;

        AppendHistory(_cpuHistory, cpu);
        AppendHistory(_memHistory, mem);

        // 固定两位显示:5% 显示为 05%,10% 显示为 10%,宽度不会跳动。
        CpuText.Text = $"{cpu:00}%";
        MemText.Text = $"{mem:00}%";
        ToolTip = $"CPU {cpu:0}% · 内存 {usedGb:0.0} / {totalGb:0.0} GB · 点击清理 · 拖动调整位置 · 右键菜单";

        if (_hovering) UpdateGraph();
    }

    private static void AppendHistory(List<double> history, double value)
    {
        history.Add(value);
        if (history.Count > HistoryCapacity)
        {
            history.RemoveAt(0);
        }
    }

    private MonitorHistoryLayout _historyLayout;

    public void SetHistoryLayout(MonitorHistoryLayout layout)
    {
        if (_historyLayout == layout) return;
        _historyLayout = layout;
        if (_graphWindow?.IsVisible != true) return;
        UpdateGraph();
        PositionGraph();
    }

    public void SetHistoryEnabled(bool enabled)
    {
        if (_historyEnabled == enabled) return;
        _historyEnabled = enabled;
        if (!enabled) HideGraph();
        else if (IsVisible && Pill.IsMouseOver) ShowGraph();
    }

    private void ShowGraph()
    {
        if (!_historyEnabled) return;
        _hovering = true;
        if (_dragging) return;

        if (_graphWindow == null)
        {
            _graphWindow = new MonitorGraphWindow();
        }

        UpdateGraph();
        PositionGraph();
        if (!_graphWindow.IsVisible)
        {
            _graphWindow.Show();
        }

        PositionGraph();
        _graphWindow.EnsureTopmost();
    }

    private void HideGraph()
    {
        _hovering = false;
        _graphWindow?.Hide();
    }

    private void UpdateGraph()
    {
        if (_graphWindow == null) return;
        UpdateGraphColors();
        _graphWindow.Update(_lastCpu, _lastMem, _cpuHistory, _memHistory, _historyLayout);
    }

    private void UpdateGraphColors()
    {
        if (_graphWindow == null) return;

        Brush background = Pill.Background;
        Brush border = Pill.BorderBrush;
        if (_skin == SystemMonitorSkin.Transparent)
        {
            background = new SolidColorBrush(Color.FromArgb(0xE6, 0x11, 0x16, 0x20));
            border = new SolidColorBrush(Color.FromArgb(0x66, 0x3A, 0x43, 0x55));
        }

        _graphWindow.ApplyColors(background, border, CpuLabel.Foreground, CpuText.Foreground, MemText.Foreground);
    }

    private void PositionGraph()
    {
        if (_graphWindow == null) return;

        _graphWindow.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = _graphWindow.DesiredSize.Width > 0 ? _graphWindow.DesiredSize.Width : 190;
        double height = _graphWindow.DesiredSize.Height > 0 ? _graphWindow.DesiredSize.Height : 74;

        double screenWidth = SystemParameters.PrimaryScreenWidth;
        double left = Left + (ActualWidth - width) / 2.0;
        left = Math.Clamp(left, 4, Math.Max(4, screenWidth - width - 4));

        double top = Top - height - 8;
        if (top < 4) top = Top + ActualHeight + 8;

        _graphWindow.Left = left;
        _graphWindow.Top = top;
    }

    private Point GetScreenDip(MouseEventArgs e)
    {
        Point p = PointToScreen(e.GetPosition(this));
        PresentationSource? source = PresentationSource.FromVisual(this);
        if (source?.CompositionTarget != null)
        {
            p = source.CompositionTarget.TransformFromDevice.Transform(p);
        }

        return p;
    }

    private void OnPillMouseLeftButtonDown(object sender, MouseButtonEventArgs e)
    {
        _dragging = true;
        _dragMoved = false;
        _dragStart = GetScreenDip(e);
        _dragStartLeft = Left;
        HideGraph();
        Pill.CaptureMouse();
        e.Handled = true;
    }

    private void OnPillMouseMove(object sender, MouseEventArgs e)
    {
        if (!_dragging) return;

        Point p = GetScreenDip(e);
        double dx = p.X - _dragStart.X;
        if (!_dragMoved && Math.Abs(dx) < 4) return;

        _dragMoved = true;
        double screenWidth = SystemParameters.PrimaryScreenWidth;
        double maxLeft = Math.Max(0, screenWidth - ActualWidth);
        Left = Math.Clamp(_dragStartLeft + dx, 0, maxLeft);
        e.Handled = true;
    }

    private void OnPillMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (!_dragging) return;

        _dragging = false;
        Pill.ReleaseMouseCapture();

        if (_dragMoved)
        {
            double screenWidth = SystemParameters.PrimaryScreenWidth;
            double newOffset = Math.Clamp(screenWidth - (Left + ActualWidth), 0, 2000);
            _lastOffset = newOffset;
            OffsetChanged?.Invoke(newOffset);
        }
        else
        {
            CleanupRequested?.Invoke();
        }

        e.Handled = true;
    }

    /// <summary>整体缩放监控小条 0.6-2.0 倍。</summary>
    public void ApplyScale(double scale)
    {
        scale = Math.Clamp(scale, 0.6, 2.0);
        if (Math.Abs(scale - _scale) < 0.001) return;

        _scale = scale;
        PillScale.ScaleX = scale;
        PillScale.ScaleY = scale;
        UpdateLayout();
    }

    /// <summary>应用任务栏监控皮肤。</summary>
    public void ApplySkin(SystemMonitorSkin skin)
    {
        if (_skin == skin) return;
        _skin = skin;

        string background;
        string border;
        string label;
        string cpu;
        string memory;
        Color? glow = null;

        switch (skin)
        {
            case SystemMonitorSkin.Light:
                background = "#EAF7F8FA";
                border = "#33000000";
                label = "#FF5B6472";
                cpu = "#FF2563EB";
                memory = "#FF16A34A";
                break;

            case SystemMonitorSkin.Neon:
                background = "#E60A0A12";
                border = "#CC22D3EE";
                label = "#FF7DD3FC";
                cpu = "#FF22D3EE";
                memory = "#FFF472B6";
                glow = Color.FromRgb(0x22, 0xD3, 0xEE);
                break;

            case SystemMonitorSkin.Sakura:
                background = "#E6FFF1F5";
                border = "#CCF9A8D4";
                label = "#FF9D5B72";
                cpu = "#FFEC4899";
                memory = "#FFF472B6";
                break;

            case SystemMonitorSkin.Ocean:
                background = "#E6082237";
                border = "#CC38BDF8";
                label = "#FF7DD3FC";
                cpu = "#FF38BDF8";
                memory = "#FF34D399";
                break;

            case SystemMonitorSkin.Forest:
                background = "#E60C2218";
                border = "#CC4ADE80";
                label = "#FF86EFAC";
                cpu = "#FF4ADE80";
                memory = "#FFA3E635";
                break;

            case SystemMonitorSkin.Sunset:
                background = "#E61F0F14";
                border = "#CCFB923C";
                label = "#FFFDBA74";
                cpu = "#FFFB923C";
                memory = "#FFF472B6";
                break;

            case SystemMonitorSkin.Cyber:
                background = "#E612001F";
                border = "#CCE879F9";
                label = "#FFC084FC";
                cpu = "#FF22D3EE";
                memory = "#FFE879F9";
                glow = Color.FromRgb(0xE8, 0x79, 0xF9);
                break;

            case SystemMonitorSkin.Glass:
                background = "#99161A22";
                border = "#99FFFFFF";
                label = "#FFCBD5E1";
                cpu = "#FF93C5FD";
                memory = "#FF86EFAC";
                break;

            case SystemMonitorSkin.Transparent:
                // 视觉上透明,但保留 alpha=1 的底色,让整个小条区域都能接收点击。
                background = "#01000000";
                border = "#01000000";
                label = "#FFE5E7EB";
                cpu = "#FF60A5FA";
                memory = "#FF34D399";
                break;

            case SystemMonitorSkin.Mint:
                background = "#F2FFFFFF";
                border = "#C6E2D7";
                label = "#51796E";
                cpu = "#147D68";
                memory = "#173E35";
                break;

            case SystemMonitorSkin.Peach:
                background = "#F2FFFCFA";
                border = "#EBCBBC";
                label = "#89675E";
                cpu = "#B84F36";
                memory = "#4D3029";
                break;

            case SystemMonitorSkin.RoseGold:
                background = "#F22D2029";
                border = "#634552";
                label = "#C0A0AC";
                cpu = "#EAB89D";
                memory = "#F8E9E9";
                break;

            case SystemMonitorSkin.IceBlue:
                background = "#F2FFFFFF";
                border = "#C4DCEB";
                label = "#56758D";
                cpu = "#176BA1";
                memory = "#203B52";
                break;

            case SystemMonitorSkin.Grape:
                background = "#F2271C39";
                border = "#574066";
                label = "#B2A0C8";
                cpu = "#C4A0FF";
                memory = "#F1E8FF";
                break;

            case SystemMonitorSkin.Sand:
                background = "#F2FFFEF8";
                border = "#DFD2AF";
                label = "#807353";
                cpu = "#96702C";
                memory = "#403824";
                break;

            case SystemMonitorSkin.Slate:
                background = "#F222252B";
                border = "#464D59";
                label = "#A1A7B3";
                cpu = "#B5C5E0";
                memory = "#EBEDF1";
                break;

            case SystemMonitorSkin.Crimson:
                background = "#F22D1721";
                border = "#65384B";
                label = "#C39AA9";
                cpu = "#FF809D";
                memory = "#FFE8EE";
                break;

            case SystemMonitorSkin.MistWhite:
                background = "#EAF8F7F4";
                border = "#70898580";
                label = "#555B63";
                cpu = "#344B61";
                memory = "#39414B";
                break;

            case SystemMonitorSkin.CharcoalGlass:
                background = "#D52A2D31";
                border = "#65B8BEC5";
                label = "#C4C9CF";
                cpu = "#F2F3F4";
                memory = "#C4D0DD";
                break;

            case SystemMonitorSkin.MoonlightBlue:
                background = "#EE233346";
                border = "#7797BAD8";
                label = "#B5C8DA";
                cpu = "#ADE0FF";
                memory = "#D2DDF5";
                break;

            default:
                background = "#CC0F1115";
                border = "#553A4355";
                label = "#FF8B93A7";
                cpu = "#FF6EA8FE";
                memory = "#FF4ADE80";
                break;
        }

        Pill.Background = new SolidColorBrush((Color)ColorConverter.ConvertFromString(background));
        Pill.BorderBrush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(border));
        CpuLabel.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(label));
        MemLabel.Foreground = CpuLabel.Foreground;
        CpuText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(cpu));
        MemText.Foreground = new SolidColorBrush((Color)ColorConverter.ConvertFromString(memory));

        ResultCaption.Foreground = CpuLabel.Foreground;
        ResultComparison.Foreground = CpuText.Foreground;
        ResultFreed.Foreground = CpuLabel.Foreground;

        Pill.Effect = glow.HasValue
            ? new DropShadowEffect
            {
                Color = glow.Value,
                BlurRadius = 14,
                ShadowDepth = 0,
                Opacity = 0.7,
            }
            : null;

        if (_graphWindow != null)
        {
            UpdateGraphColors();
        }
    }

    /// <summary>点击后立即在任务栏小条内显示清理状态。</summary>
    public void ShowCleaning()
    {
        _resultTimer.Stop();
        NormalPanel.Visibility = Visibility.Collapsed;
        ResultPanel.Visibility = Visibility.Visible;
        ResultCaption.Text = "正在清理内存…";
        ResultComparison.Text = string.Empty;
        ResultComparison.Visibility = Visibility.Collapsed;
        ResultFreed.Text = string.Empty;
        ResultFreed.Visibility = Visibility.Collapsed;

        UpdateLayout();
        ApplyPosition(_lastOffset);
    }

    /// <summary>显示清理前后对比,几秒后自动恢复。</summary>
    public void ShowCleanupResult(double beforePercent, double afterPercent, double freedGb)
    {
        _resultTimer.Stop();
        NormalPanel.Visibility = Visibility.Collapsed;
        ResultPanel.Visibility = Visibility.Visible;

        ResultCaption.Text = "内存";
        ResultComparison.Text = $"{beforePercent:0.#}%→{afterPercent:0.#}%";
        ResultComparison.Visibility = Visibility.Visible;

        ResultFreed.Text = $"释放 {freedGb:0.0}G";
        ResultFreed.Visibility = Visibility.Visible;

        UpdateLayout();
        ApplyPosition(_lastOffset);
        _resultTimer.Start();
    }

    /// <summary>清理流程异常时恢复普通显示。</summary>
    public void CancelCleanup() => RestoreNormal();

    private void RestoreNormal()
    {
        _resultTimer.Stop();
        ResultPanel.Visibility = Visibility.Collapsed;
        NormalPanel.Visibility = Visibility.Visible;

        UpdateLayout();
        ApplyPosition(_lastOffset);
    }

    /// <summary>按当前内容(CPU/内存或清理结果)测量并设置窗口大小。</summary>
    private void UpdateWindowSize()
    {
        Pill.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
        double width = Pill.DesiredSize.Width;
        double height = Pill.DesiredSize.Height;
        if (width > 0.01 && height > 0.01)
        {
            Width = width;
            Height = height;
        }
    }

    public void ApplyPosition(double offsetFromRightDip)
    {
        _lastOffset = offsetFromRightDip;
        if (_dragging) return;

        UpdateWindowSize();
        double width = double.IsNaN(Width) || Width <= 0 ? ActualWidth : Width;
        double height = double.IsNaN(Height) || Height <= 0 ? ActualHeight : Height;

        Rect work = SystemParameters.WorkArea;
        double screenWidth = SystemParameters.PrimaryScreenWidth;
        double screenHeight = SystemParameters.PrimaryScreenHeight;
        double taskbarHeight = Math.Max(0, screenHeight - work.Bottom);

        Left = Math.Max(0, screenWidth - Math.Max(0, offsetFromRightDip) - width);
        Top = taskbarHeight > 8
            ? work.Bottom + Math.Max(0, (taskbarHeight - height) / 2)
            : work.Bottom - height - 4;

        if (_hovering)
        {
            PositionGraph();
        }
    }
}
