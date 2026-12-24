using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Numerics;
using System.Runtime.InteropServices;
using Glimmer.Engine;
using Glimmer.Interop;
using Glimmer.Models;
using Vortice;
using Vortice.Direct3D;
using Vortice.Direct3D11;
using Vortice.DirectComposition;
using Vortice.DXGI;
using Vortice.Mathematics;

namespace Glimmer.Rendering;

/// <summary>
/// Windows 11 24H2+ "raised desktop" 下的桌面层渲染器。
/// 用 DirectComposition 表面绘制,窗口挂在 Progman 下、图标层 DefView 之后、壁纸 WorkerW 之前。
///
/// 渲染分两层 + GPU 薄雾:
///  - 清晰层:非柔光(非 Glow)粒子,按物理分辨率绘制,保持原始锐度;
///  - 柔光层:Glow 粒子(轨迹、散景等),按 0.4 分辨率绘制后由 GPU 线性放大;
///  - 薄雾:内置雾贴图直接作为 DirectComposition 子视觉提交,GPU 原分辨率线性采样合成,
///    每帧只更新位置/透明度,没有 CPU 像素绘制,画面最顺滑。
/// </summary>
public sealed unsafe class DesktopCompositionRenderer : IDisposable
{
    private const int GWL_STYLE = -16;
    private const int WS_CHILD = 0x40000000;
    private const int WS_VISIBLE = 0x10000000;
    private const int WS_POPUP = unchecked((int)0x80000000);
    private const int WS_EX_TRANSPARENT = 0x00000020;
    private const int WS_EX_TOOLWINDOW = 0x00000080;
    private const int WS_EX_NOACTIVATE = 0x08000000;
    private const int WS_EX_NOREDIRECTIONBITMAP = 0x00200000;
    private const uint GW_HWNDNEXT = 2;
    private const uint GW_HWNDPREV = 3;

    private const double DefaultSoftScale = 0.4;
    private const double LowSpecSoftScale = 0.25;
    private readonly double _softScale;

    private sealed class RenderTarget : IDisposable
    {
        public int Width;
        public int Height;
        public double ResolutionScale;
        public IntPtr Buffer;
        public ID3D11Texture2D? Upload;
        public IDCompositionVirtualSurface? Surface;

        public void Dispose()
        {
            try { Upload?.Dispose(); } catch { }
            try { Surface?.Dispose(); } catch { }

            Upload = null;
            Surface = null;

            if (Buffer != IntPtr.Zero)
            {
                Marshal.FreeHGlobal(Buffer);
                Buffer = IntPtr.Zero;
            }
        }
    }

    private IntPtr _hwnd;
    private readonly IntPtr _progman;
    private readonly IntPtr _shellView;
    private readonly IntPtr _worker;

    private int _pixelWidth;
    private int _pixelHeight;
    private double _scale = 1.0;
    private bool _visible = true;
    private bool _disposed;

    private ID3D11Device? _d3dDevice;
    private ID3D11DeviceContext? _d3dContext;
    private IDXGIDevice? _dxgiDevice;
    private IDCompositionDevice? _compositionDevice;
    private IDCompositionTarget? _compositionTarget;
    private IDCompositionVisual? _rootVisual;
    private IDCompositionVisual? _sharpVisual;
    private IDCompositionVisual? _softVisual;
    private IDCompositionVisual? _fogRootVisual;
    private string _adapterName = "默认适配器";

    private RenderTarget? _sharpTarget;
    private RenderTarget? _softTarget;
    private bool _sharpEmpty = true;
    private bool _softEmpty = true;

    private readonly List<IDCompositionVisual3> _mistVisualPool = new();
    private readonly List<IDCompositionVisual> _mistClipVisualPool = new();
    private static readonly double[] SurfaceScales =
        { 1.0, 0.75, 0.5, 0.375, 0.25, 0.1875, 0.125, 0.09375, 0.0625 };

    private readonly List<SpriteData?> _mistVisualSprite = new();
    private readonly List<int> _mistVisualTexW = new();
    private readonly List<int> _mistVisualTexH = new();
    private readonly List<float> _mistVisualOpacity = new();
    private readonly Dictionary<(SpriteData Sprite, int Width, int Height), IDCompositionVirtualSurface> _mistSurfaceCache = new();
    private int _mistVisibleCount;
    private bool _mistWasActive;

    public IntPtr Handle => _hwnd;

    /// <summary>实际用于渲染的显卡名称(写入自检信息)。</summary>
    public string AdapterName => _adapterName;

    /// <summary>
    /// 特效窗口应挂载的父窗口。
    /// 有独立壁纸 WorkerW 时挂在 Progman 下;新版 raised desktop 由 SHELLDLL_DefView
    /// 自己绘制壁纸,则挂在 DefView 下,才能位于壁纸之上、桌面图标列表之下。
    /// </summary>
    private IntPtr HostWindow =>
        FindWallpaperWorker() != IntPtr.Zero || _shellView == IntPtr.Zero ? _progman : _shellView;

    public bool Attached =>
        _hwnd != IntPtr.Zero &&
        _progman != IntPtr.Zero &&
        NativeMethods.IsWindow(_hwnd) &&
        NativeMethods.IsWindow(_progman) &&
        NativeMethods.GetParent(_hwnd) == HostWindow;

    /// <summary>画布宽度(DIP)</summary>
    public double WidthDip => _pixelWidth / _scale;

    /// <summary>画布高度(DIP)</summary>
    public double HeightDip => _pixelHeight / _scale;

    public DesktopCompositionRenderer(bool lowSpec = false)
    {
        _softScale = lowSpec ? LowSpecSoftScale : DefaultSoftScale;
        _progman = NativeMethods.FindWindow("Progman", null);
        if (_progman == IntPtr.Zero) throw new InvalidOperationException("找不到 Progman 窗口。");

        _shellView = NativeMethods.FindWindowEx(_progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        _worker = NativeMethods.FindWindowEx(_progman, IntPtr.Zero, "WorkerW", null);

        if (!NativeMethods.GetClientRect(_progman, out RECT rect))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "读取桌面尺寸失败。");

        _pixelWidth = Math.Max(1, rect.Width);
        _pixelHeight = Math.Max(1, rect.Height);

        // 不能使用 WS_EX_LAYERED:分层窗口在部分显卡/驱动上会走传统 GDI 分层合成,
        // 导致 DirectComposition 的内容不显示(桌面层一片空白)。透明由 DComp 预乘 Alpha 负责。
        // WS_EX_NOREDIRECTIONBITMAP 让 DWM 不为该窗口创建重定向表面,避免部分 Intel 驱动上
        // 重定向表面盖住 DirectComposition 视觉内容。
        // 直接作为 Progman 子窗口创建,避免先建 DComp Target 再 SetParent 导致部分驱动上目标失效。
        IntPtr host = _worker != IntPtr.Zero || _shellView == IntPtr.Zero ? _progman : _shellView;
        _hwnd = NativeMethods.CreateWindowEx(
            WS_EX_TRANSPARENT | WS_EX_NOACTIVATE | WS_EX_TOOLWINDOW | WS_EX_NOREDIRECTIONBITMAP,
            "STATIC", string.Empty, WS_CHILD | WS_VISIBLE,
            0, 0, _pixelWidth, _pixelHeight,
            host, IntPtr.Zero, NativeMethods.GetModuleHandle(null), IntPtr.Zero);

        if (_hwnd == IntPtr.Zero)
            throw new Win32Exception(Marshal.GetLastWin32Error(), "创建桌面层窗口失败。");

        uint dpi = NativeMethods.GetDpiForWindow(_hwnd);
        _scale = dpi > 0 ? dpi / 96.0 : 1.0;

        AttachToDesktop();
        InitializeComposition();
    }

    private void InitializeComposition()
    {
        // DWM 合成关闭时 DirectComposition 不会呈现任何内容,直接交给覆盖层兜底。
        if (NativeMethods.DwmIsCompositionEnabled(out bool compositionEnabled) == 0 && !compositionEnabled)
            throw new InvalidOperationException("DWM 桌面合成未启用。");

        IDXGIAdapter1? adapter = PickAdapter(_hwnd, out _adapterName);
        try
        {
            var result = D3D11.D3D11CreateDevice(
                adapter,
                adapter != null ? DriverType.Unknown : DriverType.Hardware,
                DeviceCreationFlags.BgraSupport,
                featureLevels: [],
                out ID3D11Device device,
                out _,
                out ID3D11DeviceContext context);
            result.CheckError();

            _d3dDevice = device;
            _d3dContext = context;
            _dxgiDevice = device.QueryInterface<IDXGIDevice>();

            _compositionDevice = DComp.DCompositionCreateDevice3<IDCompositionDevice>(device);
            _compositionDevice.CreateTargetForHwnd(_hwnd, true, out IDCompositionTarget target).CheckError();
            _compositionTarget = target;

            _rootVisual = _compositionDevice.CreateVisual();
            _compositionTarget.SetRoot(_rootVisual);

            _sharpTarget = CreateTarget(1.0);
            _softTarget = CreateTarget(_softScale);

            _sharpVisual = _compositionDevice.CreateVisual();
            _sharpVisual.SetContent(_sharpTarget.Surface);
            _rootVisual.AddVisual(_sharpVisual, true, null);

            _fogRootVisual = _compositionDevice.CreateVisual();
            _rootVisual.AddVisual(_fogRootVisual, true, null);

            _softVisual = _compositionDevice.CreateVisual();
            _softVisual.SetContent(_softTarget.Surface);
            _softVisual.SetBitmapInterpolationMode(BitmapInterpolationMode.Linear);
            _softVisual.SetTransform(Matrix3x2.CreateScale((float)(1.0 / _softScale)));
            _rootVisual.AddVisual(_softVisual, true, null);

            _compositionDevice.Commit().CheckError();
        }
        finally
        {
            adapter?.Dispose();
        }
    }

    /// <summary>
    /// 选择与桌面窗口所在显示器对应的硬件显卡。
    /// 多显示适配器环境(向日葵虚拟显示器、VNC 镜像驱动等)下默认适配器不一定是真正输出画面的显卡,
    /// 用错适配器时 DirectComposition 会成功创建但画面不会显示在屏幕上。
    /// </summary>
    private static IDXGIAdapter1? PickAdapter(IntPtr hwnd, out string adapterName)
    {
        adapterName = "默认适配器";
        try
        {
            string? targetDevice = null;
            IntPtr monitor = NativeMethods.MonitorFromWindow(hwnd, NativeMethods.MONITOR_DEFAULTTONEAREST);
            if (monitor != IntPtr.Zero)
            {
                var info = new MONITORINFOEX
                {
                    cbSize = Marshal.SizeOf<MONITORINFOEX>(),
                    szDevice = string.Empty,
                };
                if (NativeMethods.GetMonitorInfoEx(monitor, ref info)) targetDevice = info.szDevice;
            }

            using IDXGIFactory1 factory = DXGI.CreateDXGIFactory1<IDXGIFactory1>();
            IDXGIAdapter1? firstHardware = null;
            IDXGIAdapter1? bestPhysical = null;
            for (uint i = 0; i < 32; i++)
            {
                IDXGIAdapter1? adapter;
                try
                {
                    if (factory.EnumAdapters1(i, out adapter).Failure || adapter == null) break;
                }
                catch
                {
                    break;
                }

                AdapterDescription1 description = adapter.Description1;
                bool software = (description.Flags & AdapterFlags.Software) != 0 ||
                                (description.Flags & AdapterFlags.Remote) != 0 ||
                                IsVirtualAdapterName(description.Description);
                if (software)
                {
                    adapter.Dispose();
                    continue;
                }

                firstHardware ??= adapter;
                bool matched = false;
                bool hasOutput = false;
                for (uint j = 0; j < 16; j++)
                {
                    try
                    {
                        if (adapter.EnumOutputs(j, out IDXGIOutput output).Failure || output == null) break;
                        hasOutput = true;
                        bool same = targetDevice != null &&
                                    string.Equals(output.Description.DeviceName, targetDevice, StringComparison.OrdinalIgnoreCase);
                        output.Dispose();
                        if (same)
                        {
                            matched = true;
                            break;
                        }
                    }
                    catch
                    {
                        break;
                    }
                }

                if (matched)
                {
                    adapterName = description.Description;
                    if (!ReferenceEquals(firstHardware, adapter)) firstHardware?.Dispose();
                    if (bestPhysical != null && !ReferenceEquals(bestPhysical, adapter) &&
                        !ReferenceEquals(bestPhysical, firstHardware)) bestPhysical.Dispose();
                    return adapter;
                }

                bool pciVendor = description.VendorId is 0x8086 or 0x1002 or 0x10DE;
                if (hasOutput && pciVendor && bestPhysical == null)
                {
                    bestPhysical = adapter;
                    continue;
                }

                if (!ReferenceEquals(firstHardware, adapter))
                    adapter.Dispose();
            }

            if (bestPhysical != null)
            {
                adapterName = bestPhysical.Description1.Description;
                if (!ReferenceEquals(firstHardware, bestPhysical)) firstHardware?.Dispose();
                return bestPhysical;
            }

            if (firstHardware != null)
            {
                adapterName = firstHardware.Description1.Description;
                return firstHardware;
            }
        }
        catch
        {
            // 回退到系统默认适配器
        }

        return null;
    }

    private static bool IsVirtualAdapterName(string name)
    {
        if (string.IsNullOrWhiteSpace(name)) return false;
        return name.Contains("Oray", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("VNC", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Mirror", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Virtual", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Idd", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Indirect", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Remote", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Parsec", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("TeamViewer", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("ToDesk", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Sunlogin", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("RustDesk", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("VMware", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Hyper-V", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Citrix", StringComparison.OrdinalIgnoreCase) ||
               name.Contains("Basic Display", StringComparison.OrdinalIgnoreCase);
    }

    private RenderTarget CreateTarget(double resolutionScale)
    {
        int width = Math.Max(1, (int)Math.Round(_pixelWidth * resolutionScale));
        int height = Math.Max(1, (int)Math.Round(_pixelHeight * resolutionScale));

        var description = new Texture2DDescription
        {
            Width = (uint)width,
            Height = (uint)height,
            MipLevels = 1,
            ArraySize = 1,
            Format = Format.B8G8R8A8_UNorm,
            SampleDescription = new SampleDescription(1, 0),
            Usage = ResourceUsage.Default,
            BindFlags = BindFlags.None,
            CPUAccessFlags = CpuAccessFlags.None,
            MiscFlags = ResourceOptionFlags.None,
        };

        var target = new RenderTarget
        {
            Width = width,
            Height = height,
            ResolutionScale = resolutionScale,
            Upload = _d3dDevice!.CreateTexture2D(description),
            Surface = _compositionDevice!.CreateVirtualSurface(
                (uint)width,
                (uint)height,
                Format.B8G8R8A8_UNorm,
                Vortice.DXGI.AlphaMode.Premultiplied),
        };

        target.Buffer = Marshal.AllocHGlobal((IntPtr)((long)width * height * 4));
        new Span<uint>((void*)target.Buffer, width * height).Clear();
        return target;
    }

    private IntPtr FindWallpaperWorker() =>
        NativeMethods.FindWindowEx(_progman, IntPtr.Zero, "WorkerW", null);

    private void AttachToDesktop()
    {
        IntPtr host = HostWindow;
        if (NativeMethods.GetParent(_hwnd) != host)
            NativeMethods.SetParent(_hwnd, host);

        int style = NativeMethods.GetWindowLong(_hwnd, GWL_STYLE);
        style &= ~WS_POPUP;
        style |= WS_CHILD | WS_VISIBLE;
        NativeMethods.SetWindowLong(_hwnd, GWL_STYLE, style);

        IntPtr worker = FindWallpaperWorker();
        if (worker != IntPtr.Zero)
        {
            // 独立 WorkerW 承载壁纸:特效层放在图标层 DefView 之后、壁纸 WorkerW 之前。
            NativeMethods.SetWindowPos(
                _hwnd, _shellView, 0, 0, _pixelWidth, _pixelHeight,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_FRAMECHANGED);

            NativeMethods.SetWindowPos(
                worker, NativeMethods.HWND_BOTTOM, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
        else
        {
            // 新版 Windows(如 26300)的 raised desktop 没有独立 WorkerW 子窗口,
            // 壁纸由 SHELLDLL_DefView 自身绘制。挂到 DefView 下并置于其子窗口最底层:
            // 位于 DefView 背景(壁纸)之上、SysListView32(桌面图标列表)之下,
            // 图标仍在上层,点击/右键/拖选都不会被特效窗口挡住。
            NativeMethods.SetWindowPos(
                _hwnd, NativeMethods.HWND_BOTTOM, 0, 0, _pixelWidth, _pixelHeight,
                NativeMethods.SWP_NOACTIVATE | NativeMethods.SWP_SHOWWINDOW | NativeMethods.SWP_FRAMECHANGED);
        }
    }

    /// <summary>壁纸切换后 Explorer 可能改变桌面子窗口的叠放顺序。</summary>
    public void EnsureDesktopZOrder()
    {
        if (!Attached) return;

        IntPtr worker = FindWallpaperWorker();
        if (worker == IntPtr.Zero)
        {
            // 无独立壁纸 WorkerW:DefView 自身绘制壁纸,保持特效窗口在 DefView 子窗口最底层
            // (壁纸之上、图标列表 SysListView32 之下)。
            IntPtr shellView = NativeMethods.FindWindowEx(_progman, IntPtr.Zero, "SHELLDLL_DefView", null);
            if (shellView != IntPtr.Zero && NativeMethods.GetParent(_hwnd) != shellView)
            {
                NativeMethods.SetParent(_hwnd, shellView);
            }

            if (NativeMethods.GetWindow(_hwnd, GW_HWNDNEXT) != IntPtr.Zero)
            {
                NativeMethods.SetWindowPos(
                    _hwnd, NativeMethods.HWND_BOTTOM, 0, 0, 0, 0,
                    NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
            }

            return;
        }

        IntPtr shell = NativeMethods.FindWindowEx(_progman, IntPtr.Zero, "SHELLDLL_DefView", null);
        if (shell != IntPtr.Zero && NativeMethods.GetWindow(_hwnd, GW_HWNDPREV) != shell)
        {
            NativeMethods.SetWindowPos(
                _hwnd, shell, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }

        // 若 WorkerW(壁纸层)被 Explorer 提到了特效层上方,特效会被壁纸盖住而完全看不见。
        bool workerBelow = false;
        for (IntPtr next = NativeMethods.GetWindow(_hwnd, GW_HWNDNEXT);
             next != IntPtr.Zero;
             next = NativeMethods.GetWindow(next, GW_HWNDNEXT))
        {
            if (next == worker)
            {
                workerBelow = true;
                break;
            }
        }

        if (!workerBelow)
        {
            NativeMethods.SetWindowPos(
                worker, NativeMethods.HWND_BOTTOM, 0, 0, 0, 0,
                NativeMethods.SWP_NOMOVE | NativeMethods.SWP_NOSIZE | NativeMethods.SWP_NOACTIVATE);
        }
    }

    public void Render(IReadOnlyList<EffectLayer> layers)
    {
        if (_disposed || !_visible ||
            _d3dContext == null || _compositionDevice == null ||
            _sharpTarget == null || _softTarget == null || _fogRootVisual == null)
        {
            return;
        }

        // 显卡驱动重置、远程/虚拟显示器热插拔都可能导致 D3D 设备丢失。
        // 设备丢失后所有绘制与 Commit 都会静默失败,必须抛出让上层重建或回退覆盖层。
        if (_d3dDevice != null)
        {
            var reason = _d3dDevice.DeviceRemovedReason;
            if (reason.Failure) throw new InvalidOperationException($"DirectComposition 设备丢失: 0x{reason.Code:X8}");
        }

        // 某一层没有对应粒子时跳过整层(必须在其由有变空时再清一次)
        bool sharpHas = HasShapes(layers, GlowFilter.Exclude);
        bool softHas = HasShapes(layers, GlowFilter.Only);
        bool rendered = false;

        if (sharpHas || !_sharpEmpty)
        {
            RenderPass(_sharpTarget, layers, GlowFilter.Exclude);
            _sharpEmpty = !sharpHas;
            rendered = true;
        }

        if (softHas || !_softEmpty)
        {
            RenderPass(_softTarget, layers, GlowFilter.Only);
            _softEmpty = !softHas;
            rendered = true;
        }

        bool mistChanged = UpdateMistVisuals(layers);

        if (rendered || mistChanged)
        {
            _compositionDevice.Commit().CheckError();
            // 不每帧等待合成器完成:该等待会把帧率锁死在显示器刷新率,
            // 并在 120 帧下引入约 12ms 的阻塞。合成器会自行按垂直同步呈现。
        }
    }

    /// <summary>
    /// 把内置薄雾粒子同步为 DirectComposition 子视觉:每个雾团复用一个带雾贴图的虚拟表面,
    /// 每帧只更新变换矩阵与不透明度,由 GPU 按屏幕原生分辨率做线性过滤合成。
    /// </summary>
    private bool UpdateMistVisuals(IReadOnlyList<EffectLayer> layers)
    {
        if (_compositionDevice == null || _fogRootVisual == null) return false;

        int used = 0;
        for (int li = 0; li < layers.Count; li++)
        {
            EffectLayer layer = layers[li];
            double scale = layer.Scale;
            double sizeScale = Math.Max(0.1, layer.Settings.SizeScale);
            double layerOpacity = Math.Clamp(layer.Settings.Opacity * layer.OpacityMultiplier, 0.0, 1.0);
            IReadOnlyList<Particle> particles = layer.Engine.Particles;

            for (int i = 0; i < particles.Count; i++)
            {
                Particle p = particles[i];
                if (p.Shape != ShapeKind.SpriteSoft) continue;

                SpriteData? sprite = p.Sprite;
                if (sprite == null || sprite.Width <= 0 || sprite.Height <= 0) continue;
                if (layer.ColorVariant != null) sprite = layer.ColorVariant.MapSprite(sprite);
                ThemePlacement place = ThemeLayoutProjection.Project(layer.Settings.Layout, p.X, p.Y,
                    layer.Engine.SceneWidth, layer.Engine.SceneHeight);

                double alpha = Math.Clamp(p.Alpha * p.RenderAlpha * layerOpacity * place.Alpha, 0.0, 1.0);
                if (alpha <= 0.004) continue;

                // 与 PixelPainter.DrawSprite 一致:Size 是较长边的半长
                double maxSize = 2.0 * p.Size * p.RenderScale * sizeScale * scale * place.SizeScale;
                double aspect = sprite.Width / (double)sprite.Height;
                double drawWidth = aspect >= 1.0 ? maxSize : maxSize * aspect;
                double drawHeight = aspect >= 1.0 ? maxSize / aspect : maxSize;
                if (drawWidth < 1.0 || drawHeight < 1.0) continue;

                double cx = place.X * scale + layer.OffsetX;
                double cy = place.Y * scale + layer.OffsetY;

                // 选择与屏幕显示尺寸接近(略大)的预滤波贴图尺寸:
                // 既不放大导致边缘模糊,也不大幅缩小导致旋转采样闪烁/爬边
                // Ice crystals share a stable, oversampled texture tier. This avoids
                // texture-tier changes during music pulses and reduces rotating-edge shimmer.
                double sampleWidth = drawWidth;
                double sampleHeight = drawHeight * (p.PulseSprite ? 1.10 : 1.0);
                if (p.StableSprite)
                {
                    sampleWidth = sampleHeight = Math.Max(48, 2 * layer.Engine.Theme.MaxSize * sizeScale * scale * 1.5);
                }
                ChooseSurfaceSize(sprite, sampleWidth, sampleHeight, out int texW, out int texH);
                if (p.PulseSprite)
                {
                    drawWidth *= p.Flap;
                    drawHeight *= 1.0 + (1.0 - p.Flap) * 0.45;
                }

                IDCompositionVisual3 visual = EnsureMistVisual(used);
                // Clip the parent in surface coordinates; the child remains free to rotate.
                var bounds = place.Bounds;
                _mistClipVisualPool[used].SetClip(bounds.IsEmpty
                    ? new RawRectF(0, 0, _pixelWidth, _pixelHeight)
                    : new RawRectF((float)(bounds.Left * scale + layer.OffsetX), (float)(bounds.Top * scale + layer.OffsetY),
                        (float)(bounds.Right * scale + layer.OffsetX), (float)(bounds.Bottom * scale + layer.OffsetY)));
                if (!ReferenceEquals(_mistVisualSprite[used], sprite) ||
                    _mistVisualTexW[used] != texW || _mistVisualTexH[used] != texH)
                {
                    try
                    {
                        visual.SetContent(GetMistSurface(sprite, texW, texH));
                        _mistVisualSprite[used] = sprite;
                        _mistVisualTexW[used] = texW;
                        _mistVisualTexH[used] = texH;
                    }
                    catch (Exception ex)
                    {
                        Glimmer.Services.Log.Write(ex);
                        _mistVisualSprite[used] = sprite;
                        _mistVisualTexW[used] = texW;
                        _mistVisualTexH[used] = texH;
                        continue;
                    }
                }

                float sx = (float)(drawWidth / texW);
                float sy = (float)(drawHeight / texH);
                Matrix3x2 transform =
                    Matrix3x2.CreateTranslation((float)(-texW * p.PivotX), (float)(-texH * p.PivotY))
                    * Matrix3x2.CreateScale(sx, sy)
                    * Matrix3x2.CreateRotation((float)p.Rotation)
                    * Matrix3x2.CreateTranslation((float)cx, (float)cy);
                visual.SetTransform(transform);
                float alphaF = (float)alpha;
                if (Math.Abs(_mistVisualOpacity[used] - alphaF) > 0.003f)
                {
                    visual.SetOpacity(alphaF);
                    _mistVisualOpacity[used] = alphaF;
                }
                used++;
            }
        }

        bool changed = used > 0;
        if (used < _mistVisibleCount)
        {
            for (int i = used; i < _mistVisibleCount; i++)
            {
                if (_mistVisualOpacity[i] != 0f)
                {
                    _mistVisualPool[i].SetOpacity(0f);
                    _mistVisualOpacity[i] = 0f;
                }
            }
            changed = true;
        }
        else if (used > _mistVisibleCount)
        {
            changed = true;
        }
        _mistVisibleCount = used;

        if (_mistWasActive && used == 0) changed = true;
        _mistWasActive = used > 0;
        // Palette previews and repeated theme changes must not retain every GPU texture forever.
        if (_mistSurfaceCache.Count > 128)
        {
            var active = new HashSet<(SpriteData Sprite, int Width, int Height)>();
            for (int i = 0; i < used; i++)
                if (_mistVisualSprite[i] is SpriteData sprite)
                    active.Add((sprite, _mistVisualTexW[i], _mistVisualTexH[i]));
            var stale = new List<(SpriteData Sprite, int Width, int Height)>();
            foreach (var key in _mistSurfaceCache.Keys)
                if (!active.Contains(key)) stale.Add(key);
            foreach (var key in stale)
            {
                _mistSurfaceCache[key].Dispose();
                _mistSurfaceCache.Remove(key);
            }
        }
        return changed;
    }

    private IDCompositionVisual3 EnsureMistVisual(int index)
    {
        while (_mistVisualPool.Count <= index)
        {
            IDCompositionVisual baseVisual = _compositionDevice!.CreateVisual();
            IDCompositionVisual3 visual = baseVisual.QueryInterface<IDCompositionVisual3>();
            visual.SetBitmapInterpolationMode(BitmapInterpolationMode.Linear);
            IDCompositionVisual clipVisual = _compositionDevice.CreateVisual();
            clipVisual.AddVisual(visual, false, null);
            _fogRootVisual!.AddVisual(clipVisual, false, null);
            _mistClipVisualPool.Add(clipVisual);
            _mistVisualPool.Add(visual);
            _mistVisualSprite.Add(null);
            _mistVisualTexW.Add(0);
            _mistVisualTexH.Add(0);
            _mistVisualOpacity.Add(0f);
            baseVisual.Dispose();
        }

        return _mistVisualPool[index];
    }

    private static void ChooseSurfaceSize(SpriteData sprite, double drawWidth, double drawHeight,
        out int texW, out int texH)
    {
        double need = Math.Max(drawWidth, drawHeight);
        double best = 1.0;

        for (int i = 0; i < SurfaceScales.Length; i++)
        {
            double scale = SurfaceScales[i];
            int w = (int)Math.Round(sprite.Width * scale);
            int h = (int)Math.Round(sprite.Height * scale);
            if (w < 2 || h < 2 || Math.Max(w, h) < 8) break;
            if (Math.Max(w, h) < need) break;
            best = scale;
        }

        texW = Math.Max(1, (int)Math.Round(sprite.Width * best));
        texH = Math.Max(1, (int)Math.Round(sprite.Height * best));
    }

    private IDCompositionVirtualSurface GetMistSurface(SpriteData sprite, int texW, int texH)
    {
        var key = (sprite, texW, texH);
        if (_mistSurfaceCache.TryGetValue(key, out IDCompositionVirtualSurface? existing))
        {
            return existing;
        }

        uint[] pixels = (texW == sprite.Width && texH == sprite.Height)
            ? sprite.Pixels
            : ResampleArea(sprite.Pixels, sprite.Width, sprite.Height, texW, texH);

        IDCompositionVirtualSurface surface = _compositionDevice!.CreateVirtualSurface(
            (uint)texW,
            (uint)texH,
            Format.B8G8R8A8_UNorm,
            Vortice.DXGI.AlphaMode.Premultiplied);

        try
        {
            var description = new Texture2DDescription
            {
                Width = (uint)texW,
                Height = (uint)texH,
                MipLevels = 1,
                ArraySize = 1,
                Format = Format.B8G8R8A8_UNorm,
                SampleDescription = new SampleDescription(1, 0),
                Usage = ResourceUsage.Default,
                BindFlags = BindFlags.None,
                CPUAccessFlags = CpuAccessFlags.None,
                MiscFlags = ResourceOptionFlags.None,
            };
            using ID3D11Texture2D upload = _d3dDevice!.CreateTexture2D(description);

            fixed (uint* ptr = pixels)
            {
                _d3dContext!.UpdateSubresource(
                    new ReadOnlySpan<uint>(ptr, texW * texH),
                    upload,
                    0,
                    (uint)(texW * 4),
                    0,
                    null);
            }

            using (IDXGISurface dxgiSurface = surface.BeginDraw<IDXGISurface>(null, out Int2 updateOffset))
            using (ID3D11Texture2D targetTexture = dxgiSurface.QueryInterface<ID3D11Texture2D>())
            {
                _d3dContext!.CopySubresourceRegion(
                    targetTexture,
                    0,
                    (uint)updateOffset.X,
                    (uint)updateOffset.Y,
                    0,
                    upload,
                    0,
                    null);
            }

            surface.EndDraw();
            _mistSurfaceCache[key] = surface;
            return surface;
        }
        catch
        {
            surface.Dispose();
            throw;
        }
    }

    /// <summary>按面积权重对预乘 Alpha 贴图做高质量缩放(用于生成接近显示尺寸的预滤波贴图)。</summary>
    private static uint[] ResampleArea(uint[] src, int sw, int sh, int dw, int dh)
    {
        var dst = new uint[dw * dh];
        double scaleX = sw / (double)dw;
        double scaleY = sh / (double)dh;

        for (int y = 0; y < dh; y++)
        {
            double sy0 = y * scaleY;
            double sy1 = sy0 + scaleY;
            int iy0 = Math.Max(0, (int)Math.Floor(sy0));
            int iy1 = Math.Min(sh - 1, (int)Math.Ceiling(sy1) - 1);

            for (int x = 0; x < dw; x++)
            {
                double sx0 = x * scaleX;
                double sx1 = sx0 + scaleX;
                int ix0 = Math.Max(0, (int)Math.Floor(sx0));
                int ix1 = Math.Min(sw - 1, (int)Math.Ceiling(sx1) - 1);

                double a = 0, r = 0, g = 0, b = 0, wsum = 0;

                for (int yy = iy0; yy <= iy1; yy++)
                {
                    double wy = Math.Min(yy + 1, sy1) - Math.Max(yy, sy0);
                    if (wy <= 0) continue;
                    int row = yy * sw;

                    for (int xx = ix0; xx <= ix1; xx++)
                    {
                        double wx = Math.Min(xx + 1, sx1) - Math.Max(xx, sx0);
                        if (wx <= 0) continue;
                        double weight = wx * wy;
                        wsum += weight;

                        uint p = src[row + xx];
                        a += ((p >> 24) & 0xFF) * weight;
                        r += ((p >> 16) & 0xFF) * weight;
                        g += ((p >> 8) & 0xFF) * weight;
                        b += (p & 0xFF) * weight;
                    }
                }

                if (wsum > 0)
                {
                    a /= wsum; r /= wsum; g /= wsum; b /= wsum;
                }

                uint A = (uint)Math.Clamp((int)(a + 0.5), 0, 255);
                uint R = (uint)Math.Clamp((int)(r + 0.5), 0, 255);
                uint G = (uint)Math.Clamp((int)(g + 0.5), 0, 255);
                uint B = (uint)Math.Clamp((int)(b + 0.5), 0, 255);
                dst[y * dw + x] = (A << 24) | (R << 16) | (G << 8) | B;
            }
        }

        return dst;
    }

    private static bool HasShapes(IReadOnlyList<EffectLayer> layers, GlowFilter filter)
    {
        for (int i = 0; i < layers.Count; i++)
        {
            EffectLayer layer = layers[i];

            for (int j = 0; j < layer.Engine.Particles.Count; j++)
            {
                if (PixelPainter.IncludeShape(layer.Engine.Particles[j].Shape, filter)) return true;
            }

            for (int j = 0; j < layer.Engine.Trails.Count; j++)
            {
                if (PixelPainter.IncludeShape(layer.Engine.Trails[j].Shape, filter)) return true;
            }
            for (int j = 0; j < layer.Engine.Texts.Count; j++)
            {
                if (PixelPainter.IncludeShape(layer.Engine.Texts[j].Shape, filter)) return true;
            }
            for (int j = 0; j < layer.Engine.Surprises.Count; j++)
                if (PixelPainter.IncludeShape(layer.Engine.Surprises[j].Shape, filter)) return true;

            if (layer.Engine.Pet is Particle pet && PixelPainter.IncludeShape(pet.Shape, filter))
            {
                return true;
            }
        }

        return false;
    }

    private void RenderPass(RenderTarget target, IReadOnlyList<EffectLayer> layers, GlowFilter filter)
    {
        if (target.Surface == null || target.Upload == null || target.Buffer == IntPtr.Zero) return;

        int width = target.Width;
        int height = target.Height;
        double resolutionScale = target.ResolutionScale;

        new Span<uint>((void*)target.Buffer, width * height).Clear();

        for (int i = 0; i < layers.Count; i++)
        {
            EffectLayer layer = layers[i];
            PixelPainter.Draw(
                (uint*)target.Buffer,
                width,
                height,
                width,
                layer.Scale * resolutionScale,
                layer.Settings.SizeScale,
                layer.Settings.Opacity,
                layer.Engine.Particles,
                layer.Engine.Trails,
                layer.Engine.Pet,
                layer.OffsetX * resolutionScale,
                layer.OffsetY * resolutionScale,
                filter,
                layer.Engine.Texts,
                layer.TintR,
                layer.TintG,
                layer.TintB,
                layer.OpacityMultiplier,
                layer.WallpaperLuminance,
                layer.ColorVariant,
                layer.Settings.Layout, layer.Engine.SceneWidth, layer.Engine.SceneHeight,
                layer.Engine.Surprises);
        }

        _d3dContext!.UpdateSubresource(
            new ReadOnlySpan<uint>((void*)target.Buffer, width * height),
            target.Upload,
            0,
            (uint)(width * 4),
            0,
            null);

        using (IDXGISurface dxgiSurface = target.Surface.BeginDraw<IDXGISurface>(null, out Int2 updateOffset))
        using (ID3D11Texture2D targetTexture = dxgiSurface.QueryInterface<ID3D11Texture2D>())
        {
            _d3dContext.CopySubresourceRegion(
                targetTexture,
                0,
                (uint)updateOffset.X,
                (uint)updateOffset.Y,
                0,
                target.Upload,
                0,
                null);
        }

        target.Surface.EndDraw();
    }

    public CursorInfo ReadCursor()
    {
        if (_hwnd == IntPtr.Zero) return default;

        if (!NativeMethods.GetCursorPos(out POINT point)) return default;
        if (!NativeMethods.GetWindowRect(_hwnd, out RECT rect)) return default;

        return new CursorInfo(
            Valid: true,
            X: (point.X - rect.Left) / _scale,
            Y: (point.Y - rect.Top) / _scale);
    }

    public void SetVisible(bool visible)
    {
        _visible = visible;
        if (_hwnd == IntPtr.Zero) return;

        NativeMethods.ShowWindow(
            _hwnd,
            visible ? NativeMethods.SW_SHOWNOACTIVATE : NativeMethods.SW_HIDE);
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;

        try
        {
            _compositionDevice?.WaitForCommitCompletion();
        }
        catch
        {
            // 忽略
        }

        if (_hwnd != IntPtr.Zero)
        {
            try
            {
                NativeMethods.DestroyWindow(_hwnd);
            }
            catch
            {
                // 忽略
            }

            _hwnd = IntPtr.Zero;
        }

        for (int i = 0; i < _mistVisualPool.Count; i++)
        {
            DisposeQuietly(_mistVisualPool[i]);
        }
        _mistVisualPool.Clear();
        foreach (var clipVisual in _mistClipVisualPool) DisposeQuietly(clipVisual);
        _mistClipVisualPool.Clear();
        _mistVisualSprite.Clear();
        _mistVisualTexW.Clear();
        _mistVisualTexH.Clear();
        _mistVisualOpacity.Clear();
        foreach (IDCompositionVirtualSurface surface in _mistSurfaceCache.Values)
        {
            DisposeQuietly(surface);
        }
        _mistSurfaceCache.Clear();
        _mistVisibleCount = 0;

        _sharpTarget?.Dispose();
        _softTarget?.Dispose();
        _sharpTarget = null;
        _softTarget = null;

        DisposeQuietly(_sharpVisual);
        DisposeQuietly(_softVisual);
        DisposeQuietly(_fogRootVisual);
        DisposeQuietly(_rootVisual);
        DisposeQuietly(_compositionTarget);
        DisposeQuietly(_compositionDevice);
        DisposeQuietly(_dxgiDevice);
        DisposeQuietly(_d3dContext);
        DisposeQuietly(_d3dDevice);

        _sharpVisual = null;
        _softVisual = null;
        _fogRootVisual = null;
        _rootVisual = null;
        _compositionTarget = null;
        _compositionDevice = null;
        _dxgiDevice = null;
        _d3dContext = null;
        _d3dDevice = null;
    }

    private static void DisposeQuietly(IDisposable? disposable)
    {
        try
        {
            disposable?.Dispose();
        }
        catch
        {
            // 忽略
        }
    }
}
