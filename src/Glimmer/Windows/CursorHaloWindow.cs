using System;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Glimmer.Interop;

namespace Glimmer.Windows;

internal sealed class CursorHaloWindow : Window
{
    [StructLayout(LayoutKind.Sequential)]
    private struct CursorInfo { public int Size; public int Flags; public IntPtr Cursor; public POINT Position; }
    [DllImport("user32.dll")] private static extern bool GetCursorInfo(ref CursorInfo info);
    private readonly DispatcherTimer _timer=new(DispatcherPriority.Input){Interval=TimeSpan.FromMilliseconds(16)};
    private IntPtr _handle;
    private int _lastX=int.MinValue,_lastY=int.MinValue;
    internal CursorHaloWindow(int diameter)
    {
        Title="鼠标透明光晕";
        Width=Height=diameter;
        WindowStyle=WindowStyle.None;AllowsTransparency=true;Background=Brushes.Transparent;
        ResizeMode=ResizeMode.NoResize;ShowInTaskbar=false;ShowActivated=false;Focusable=false;Topmost=true;IsHitTestVisible=false;
        WindowStartupLocation=WindowStartupLocation.Manual;
        var glow=new RadialGradientBrush();
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(100,55,157,245),0));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(40,55,157,245),.35));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(8,55,157,245),.75));
        glow.GradientStops.Add(new GradientStop(Color.FromArgb(0,55,157,245),1));
        glow.Freeze();Content=new Ellipse{Fill=glow};
        SourceInitialized+=(_,_)=>
        {
            _handle=new WindowInteropHelper(this).Handle;
            NativeMethods.SetWindowLong(_handle,NativeMethods.GWL_EXSTYLE,NativeMethods.GetWindowLong(_handle,NativeMethods.GWL_EXSTYLE)
                |NativeMethods.WS_EX_TRANSPARENT|NativeMethods.WS_EX_TOOLWINDOW|NativeMethods.WS_EX_NOACTIVATE);
        };
        _timer.Tick+=(_,_)=>FollowPointer();
        Closed+=(_,_)=>_timer.Stop();
    }
    internal void Start(){new WindowInteropHelper(this).EnsureHandle();FollowPointer();_timer.Start();}
    internal void SetDiameter(int diameter)
    {
        if (Width==diameter) return;
        Width=Height=diameter;
        _lastX=int.MinValue;
        FollowPointer();
    }
    private void FollowPointer()
    {
        var info=new CursorInfo{Size=Marshal.SizeOf<CursorInfo>()};
        if(!GetCursorInfo(ref info)||(info.Flags&1)==0){if(IsVisible)Hide();return;}
        if(!IsVisible){Show();_lastX=int.MinValue;}
        if(info.Position.X==_lastX&&info.Position.Y==_lastY)return;
        var dpi=VisualTreeHelper.GetDpi(this);
        int width=(int)Math.Round(Width*dpi.DpiScaleX),height=(int)Math.Round(Height*dpi.DpiScaleY);
        NativeMethods.SetWindowPos(_handle,NativeMethods.HWND_TOPMOST,info.Position.X-width/2,info.Position.Y-height/2,width,height,NativeMethods.SWP_NOACTIVATE);
        _lastX=info.Position.X;_lastY=info.Position.Y;
    }
}
