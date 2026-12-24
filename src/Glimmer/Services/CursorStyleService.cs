using System;
using System.IO;
using System.Runtime.InteropServices;
using Glimmer.Models;

namespace Glimmer.Services;

internal interface ICursorSystem
{
    bool Apply(string cursorPath,int size,CursorRole role);
    bool Restore();
}

internal sealed class WindowsCursorSystem : ICursorSystem
{
    [DllImport("user32.dll",CharSet=CharSet.Unicode,SetLastError=true)]
    private static extern IntPtr LoadImage(IntPtr instance,string name,uint type,int cx,int cy,uint flags);
    [DllImport("user32.dll",SetLastError=true)]
    private static extern bool SetSystemCursor(IntPtr cursor,uint id);
    [DllImport("user32.dll")] private static extern bool DestroyCursor(IntPtr cursor);
    [DllImport("user32.dll",EntryPoint="SystemParametersInfoW",SetLastError=true)]
    private static extern bool SystemParametersInfo(uint action,uint param,IntPtr value,uint flags);
    public bool Apply(string cursorPath,int size,CursorRole role)
    {
        // LoadCursorFromFile scales animated cursors to the Windows default size.
        const uint imageCursor = 2;
        const uint loadFromFile = 0x10;
        var cursor = LoadImage(IntPtr.Zero, cursorPath, imageCursor, size, size, loadFromFile);
        if(cursor==IntPtr.Zero)return false;
        if(SetSystemCursor(cursor,(uint)role))return true; // Windows owns the cursor after success.
        DestroyCursor(cursor);return false;
    }
    public bool Restore()=>SystemParametersInfo(0x0057,0,IntPtr.Zero,0); // Reload user's Windows cursor scheme.
}

internal sealed class CursorStyleService : IDisposable
{
    private readonly ICursorSystem _system;
    private readonly string _directory;
    private string Marker=>Path.Combine(_directory,"cursor-active");
    private bool _active;
    private (CursorPalette Palette,int Size)? _applied;
    internal bool IsActive => _active;
    public string Status { get; private set; }="未启用 · 使用 Windows 原有鼠标";
    internal CursorStyleService(ICursorSystem system,string directory)
    { _system=system;_directory=directory; }
    internal void Update(bool enabled,CursorPalette palette,int size)
    {
        size=Math.Clamp(size,24,64);
        if (!enabled) { Restore(); return; }
        if (_active&&_applied==(palette,size)) return;
        try
        {
            Directory.CreateDirectory(_directory);
            if (!_active&&File.Exists(Marker)&&!_system.Restore())
            { Status="无法恢复上次鼠标样式，请重试";return; }
            var assets=new System.Collections.Generic.List<(string Path,CursorRole Role)>();
            foreach(var role in Enum.GetValues<CursorRole>())
            {
                bool animated=role is CursorRole.Wait or CursorRole.Working;
                string path=Path.Combine(_directory,$"v{CursorArtwork.AssetVersion}-{palette}-{role}-{size}.{(animated?"ani":"cur")}");
                if(!File.Exists(path))File.WriteAllBytes(path,animated?CursorArtwork.AnimatedBytes(palette,size,role):CursorArtwork.CursorBytes(palette,size,role));
                assets.Add((path,role));
            }
            File.WriteAllText(Marker,"Restore Windows cursor scheme on next start.");
            foreach(var asset in assets)
            {
                if (_system.Apply(asset.Path,CursorArtwork.CanvasSize(size),asset.Role))continue;
                Restore();Status="整套鼠标样式应用失败，已尝试恢复 Windows 原样，请重试";return;
            }
            _active=true;_applied=(palette,size);
            Status=$"已开启 · 桌面助手 · {CursorArtwork.PaletteName(palette)} · 整套 {assets.Count} 种指针 · {size}px";
        }
        catch(Exception ex) { Log.Write(ex);Restore();Status="鼠标样式应用失败，已尝试恢复 Windows 原样，请重试"; }
    }
    internal bool Restore()
    {
        try
        {
            if((_active||File.Exists(Marker))&&!_system.Restore())
            {Status="恢复 Windows 鼠标失败，请点击恢复重试";return false;}
            _active=false;_applied=null;
            if(File.Exists(Marker))File.Delete(Marker);
            Status="未启用 · 使用 Windows 原有鼠标";return true;
        }
        catch(Exception ex){Log.Write(ex);Status="恢复 Windows 鼠标失败，请重试";return false;}
    }
    public void Dispose()=>Restore();
}

