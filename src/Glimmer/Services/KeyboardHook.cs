using System;
using System.Runtime.InteropServices;
using Glimmer.Interop;

namespace Glimmer.Services;

/// <summary>全局键盘监听(低级键盘钩子,只读取按键,不拦截事件)。</summary>
internal sealed class KeyboardHook : IDisposable
{
    private NativeMethods.LowLevelKeyboardProc? _proc;
    private IntPtr _hook;
    private bool _disposed;

    public event Action<int>? KeyPressed;

    public KeyboardHook()
    {
        try
        {
            _proc = HookCallback;
            _hook = NativeMethods.SetWindowsHookExKeyboard(
                NativeMethods.WH_KEYBOARD_LL, _proc, NativeMethods.GetModuleHandle(null), 0);
        }
        catch
        {
            _hook = IntPtr.Zero;
        }
    }

    private IntPtr HookCallback(int nCode, IntPtr wParam, IntPtr lParam)
    {
        if (nCode >= 0 && (wParam == (IntPtr)NativeMethods.WM_KEYDOWN || wParam == (IntPtr)NativeMethods.WM_SYSKEYDOWN))
        {
            try
            {
                var info = Marshal.PtrToStructure<NativeMethods.KBDLLHOOKSTRUCT>(lParam);
                int vk = (int)info.vkCode;
                if (vk == 0xE5) // VK_PROCESSKEY:中文输入法激活时取回真实按键
                {
                    try
                    {
                        uint real = NativeMethods.ImmGetVirtualKey(NativeMethods.GetForegroundWindow());
                        if (real != 0 && real != 0xE5) vk = (int)real;
                    }
                    catch
                    {
                        // 忽略
                    }
                }

                if (vk != 0xE5) KeyPressed?.Invoke(vk);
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
