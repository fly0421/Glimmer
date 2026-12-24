using System;
using System.Runtime.InteropServices;
using Glimmer.Interop;

namespace Glimmer.Services;

/// <summary>全局鼠标滚轮监听(低级鼠标钩子,只读取滚轮增量,不拦截事件)。</summary>
internal sealed class WheelHook : IDisposable
{
    private NativeMethods.LowLevelMouseProc? _proc;
    private IntPtr _hook;
    private bool _disposed;

    public event Action<int>? WheelScrolled;

    public WheelHook()
    {
        try
        {
            _proc = HookCallback;
            _hook = NativeMethods.SetWindowsHookEx(
                NativeMethods.WH_MOUSE_LL, _proc, NativeMethods.GetModuleHandle(null), 0);
        }
        catch
        {
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && wParam == (IntPtr)NativeMethods.WM_MOUSEWHEEL)
        {
            try
            {
                var info = Marshal.PtrToStructure<NativeMethods.MSLLHOOKSTRUCT>(lParam);
                int delta = (short)((info.mouseData >> 16) & 0xFFFF);
                if (delta != 0) WheelScrolled?.Invoke(delta);
            }
            catch
            {
                // 忽略
            }
        }

        return NativeMethods.CallNextHookEx(_hook, nCode, wParam, lParam);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        if (_hook != IntPtr.Zero)
        {
            try { NativeMethods.UnhookWindowsHookEx(_hook); } catch { }
            _hook = IntPtr.Zero;
        }

        _proc = null;
    }
}
