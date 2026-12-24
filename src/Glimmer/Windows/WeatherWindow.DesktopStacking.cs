using System;
using System.Collections.Generic;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using Glimmer.Interop;

namespace Glimmer.Windows;

internal static class DesktopWidgetStacking
{
    private const uint PreviousWindow = 3; // GW_HWNDPREV
    private const int TopmostStyle = 0x00000008; // WS_EX_TOPMOST
    private static readonly HashSet<Window> Widgets = new();
    private static readonly DispatcherTimer Timer = new(DispatcherPriority.Background)
    {
        Interval = TimeSpan.FromMilliseconds(250),
    };

    [DllImport("user32.dll")]
    private static extern IntPtr GetShellWindow();

    [DllImport("user32.dll")]
    private static extern bool IsIconic(IntPtr window);

    [DllImport("user32.dll")]
    private static extern bool IsWindowVisible(IntPtr window);

    static DesktopWidgetStacking() => Timer.Tick += (_, _) => Refresh();

    internal static void Register(Window widget)
    {
        widget.Loaded += (_, _) => UpdateRegistration(widget);
        widget.IsVisibleChanged += (_, _) => UpdateRegistration(widget);
        widget.Closed += (_, _) => Remove(widget);
    }

    private static void UpdateRegistration(Window widget)
    {
        if (widget.Visibility == Visibility.Visible && widget.IsLoaded)
        {
            Widgets.Add(widget);
            Timer.Start();
        }
        else Remove(widget);
    }

    private static void Remove(Window widget)
    {
        Widgets.Remove(widget);
        if (Widgets.Count == 0) Timer.Stop();
    }

    private static void Refresh()
    {
        IntPtr foreground = NativeMethods.GetForegroundWindow();
        IntPtr desktop = foreground == IntPtr.Zero
            ? GetShellWindow()
            : NativeMethods.GetAncestor(foreground, 2); // GA_ROOT
        if (desktop == IntPtr.Zero || NativeMethods.GetWindowClass(desktop) is not ("Progman" or "WorkerW"))
            return;

        // Showing a window can synchronously raise visibility events.
        foreach (Window widget in new List<Window>(Widgets))
        {
            if (widget.Visibility != Visibility.Visible) continue;
            IntPtr hwnd = new WindowInteropHelper(widget).Handle;
            if (hwnd == IntPtr.Zero) continue;

            if (IsIconic(hwnd) || !IsWindowVisible(hwnd))
                NativeMethods.ShowWindow(hwnd, NativeMethods.SW_SHOWNOACTIVATE);

            // Pinned notes keep their own topmost setting.
            if (widget.Topmost || IsAboveDesktop(hwnd, desktop)) continue;
            IntPtr aboveDesktop = NativeMethods.GetWindow(desktop, PreviousWindow);
            if (aboveDesktop != IntPtr.Zero &&
                (NativeMethods.GetWindowLong(aboveDesktop, NativeMethods.GWL_EXSTYLE) & TopmostStyle) != 0)
                aboveDesktop = NativeMethods.HWND_TOP;

            NativeMethods.SetWindowPos(hwnd, aboveDesktop, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
    }

    private static bool IsAboveDesktop(IntPtr widget, IntPtr desktop)
    {
        for (IntPtr window = NativeMethods.GetWindow(desktop, PreviousWindow);
             window != IntPtr.Zero; window = NativeMethods.GetWindow(window, PreviousWindow))
        {
            if (window == widget) return true;
        }
        return false;
    }
}
