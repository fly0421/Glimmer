using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using Glimmer.Interop;
using Glimmer.Models;

namespace Glimmer.Windows;

/// <summary>
/// 悬停任务栏监控小条时显示的最近 60 秒 CPU / 内存迷你曲线。
/// </summary>
public partial class MonitorGraphWindow : Window
{
    private const double ChartWidth = 168;
    private const double ChartHeight = 38;
    private const int MaxPoints = 60;
    private const double RowHeight = 24;
    private const int SamplesPerBar = 5;

    private IntPtr _hwnd;

    public MonitorGraphWindow()
    {
        InitializeComponent();
        SourceInitialized += OnSourceInitialized;
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _hwnd = new WindowInteropHelper(this).Handle;
        int exStyle = NativeMethods.GetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE);
        exStyle |= NativeMethods.WS_EX_TRANSPARENT
                   | NativeMethods.WS_EX_TOOLWINDOW
                   | NativeMethods.WS_EX_NOACTIVATE;
        NativeMethods.SetWindowLong(_hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
    }

    public void EnsureTopmost()
    {
        if (_hwnd == IntPtr.Zero) return;

        NativeMethods.SetWindowPos(
            _hwnd,
            NativeMethods.HWND_TOPMOST,
            0, 0, 0, 0,
            NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
    }

    public void ApplyColors(Brush background, Brush border, Brush label, Brush cpu, Brush memory)
    {
        Card.Background = background;
        Card.BorderBrush = border;
        CpuText.Foreground = cpu;
        MemText.Foreground = memory;
        CpuLine.Stroke = cpu;
        MemLine.Stroke = memory;
        SplitCpuText.Foreground = SplitCpuLine.Stroke = CpuBars.Fill = cpu;
        SplitMemText.Foreground = SplitMemLine.Stroke = MemBars.Fill = memory;
        ScaleTop.Foreground = ScaleBottom.Foreground = label;

        Color lineColor = label is SolidColorBrush solid
            ? Color.FromArgb(0x33, solid.Color.R, solid.Color.G, solid.Color.B)
            : Color.FromArgb(0x22, 0xFF, 0xFF, 0xFF);
        var gridBrush = new SolidColorBrush(lineColor);
        GridTop.Stroke = gridBrush;
        GridMid.Stroke = gridBrush;
        GridBottom.Stroke = gridBrush;
        CpuBaseline.Stroke = MemBaseline.Stroke = gridBrush;
    }

    public void Update(double cpuPercent, double memoryPercent,
        IReadOnlyList<double> cpuHistory, IReadOnlyList<double> memoryHistory, MonitorHistoryLayout layout)
    {
        string cpu = $"CPU {Math.Clamp(cpuPercent, 0.0, 100.0):0}%";
        string memory = $"内存 {Math.Clamp(memoryPercent, 0.0, 100.0):0}%";

        bool shared = layout == MonitorHistoryLayout.SharedChart;
        SharedChart.Visibility = shared ? Visibility.Visible : Visibility.Collapsed;
        SeparateCharts.Visibility = shared ? Visibility.Collapsed : Visibility.Visible;
        if (shared)
        {
            CpuText.Text = cpu;
            MemText.Text = memory;
            CpuLine.Points = BuildPoints(cpuHistory, ChartHeight);
            MemLine.Points = BuildPoints(memoryHistory, ChartHeight);
            return;
        }

        SplitCpuText.Text = cpu;
        SplitMemText.Text = memory;
        bool bars = layout == MonitorHistoryLayout.Bars;
        CpuBars.Visibility = MemBars.Visibility = bars ? Visibility.Visible : Visibility.Collapsed;
        SplitCpuLine.Visibility = SplitMemLine.Visibility = bars ? Visibility.Collapsed : Visibility.Visible;
        if (bars)
        {
            CpuBars.Data = BuildBars(cpuHistory);
            MemBars.Data = BuildBars(memoryHistory);
        }
        else
        {
            SplitCpuLine.Points = BuildPoints(cpuHistory, RowHeight);
            SplitMemLine.Points = BuildPoints(memoryHistory, RowHeight);
        }
    }

    private static Geometry BuildBars(IReadOnlyList<double> values)
    {
        int count = Math.Min(values.Count, MaxPoints);
        double slotWidth = ChartWidth / (MaxPoints / SamplesPerBar);
        var bars = new GeometryGroup();
        for (int end = values.Count, slot = 1; end > values.Count - count; slot++)
        {
            int start = Math.Max(values.Count - count, end - SamplesPerBar);
            double total = 0;
            for (int i = start; i < end; i++) total += Math.Clamp(values[i], 0, 100);
            double height = Math.Max(1, (RowHeight - 2) * (total / (end - start)) / 100);
            bars.Children.Add(new RectangleGeometry(
                new Rect(ChartWidth - slot * slotWidth + 1, RowHeight - 1 - height, slotWidth - 3, height), 1, 1));
            end = start;
        }
        bars.Freeze();
        return bars;
    }

    private static PointCollection BuildPoints(IReadOnlyList<double> values, double height)
    {
        var points = new PointCollection();
        int count = Math.Min(values.Count, MaxPoints);
        if (count <= 0) return points;

        double step = (ChartWidth - 2) / (MaxPoints - 1);
        double top = 1.0;
        double bottom = height - 1.0;

        for (int i = 0; i < count; i++)
        {
            double value = Math.Clamp(values[values.Count - count + i], 0.0, 100.0);
            double x = ChartWidth - 1 - (count - 1 - i) * step;
            double y = bottom - (value / 100.0) * (bottom - top);
            points.Add(new Point(x, y));
        }

        return points;
    }
}
