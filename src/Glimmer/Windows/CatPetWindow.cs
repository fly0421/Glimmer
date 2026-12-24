using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Glimmer.Interop;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

/// <summary>
/// 桌面宠物挂件:原创矢量绘制的小动物,敲键盘时抬爪敲键盘并显示键名,移动鼠标时转头伸爪跟随。
/// 支持悬停半透明、右键暂停/隐藏,低耗能模式下降低动画帧率。
/// </summary>
public sealed class CatPetWindow : Window
{
    private readonly CatPetView _view = new();
    private readonly DispatcherTimer _timer = new(DispatcherPriority.Render) { Interval = TimeSpan.FromMilliseconds(33) };
    private readonly ContextMenu _menu = new();
    private readonly MenuItem _pauseItem;
    private readonly MenuItem _feedItem;
    private readonly MenuItem _headerItem;
    private readonly TextBlock _headerTitle = new();
    private readonly TextBlock _headerStats = new();
    private readonly List<(MenuItem Item, CatPetSkin Skin)> _skinMenuItems = new();
    private UiTheme _menuTheme = (UiTheme)(-1);

    private static readonly Geometry FishGeometry = Geometry.Parse("M1.5,8 C3.5,4.2 9.5,4.2 12.5,8 C9.5,11.8 3.5,11.8 1.5,8 Z M12.5,8 L15.5,5 L15.5,11 Z");
    private static readonly Geometry HomeGeometry = Geometry.Parse("M2.5,8.2 L8,3 L13.5,8.2 M4.2,7.2 V13.2 H11.8 V7.2");
    private static readonly Geometry PauseGeometry = Geometry.Parse("M4.5,3.5 H7 V12.5 H4.5 Z M9,3.5 H11.5 V12.5 H9 Z");
    private static readonly Geometry PlayGeometry = Geometry.Parse("M5,3.2 L12.5,8 L5,12.8 Z");
    private static readonly Geometry EyeOffGeometry = Geometry.Parse("M2,8 C4.5,4.5 11.5,4.5 14,8 C11.5,11.5 4.5,11.5 2,8 Z M3.2,3.2 L12.8,12.8");
    private static readonly Geometry ClockGeometry = MakeGeometryGroup(
        new EllipseGeometry(new Point(8, 8), 5.4, 5.4),
        Geometry.Parse("M8,4.8 L8,8.2 L10.4,9.6"));
    private static readonly Geometry PawGeometry = MakeGeometryGroup(
        new EllipseGeometry(new Point(8, 10.3), 3.4, 2.8),
        new EllipseGeometry(new Point(3.8, 7.4), 1.5, 1.9),
        new EllipseGeometry(new Point(6.4, 4.9), 1.5, 1.9),
        new EllipseGeometry(new Point(9.6, 4.9), 1.5, 1.9),
        new EllipseGeometry(new Point(12.2, 7.4), 1.5, 1.9));
    private static readonly Geometry PaletteGeometry = MakeGeometryGroup(
        new EllipseGeometry(new Point(8, 8.4), 5.8, 5.0),
        new EllipseGeometry(new Point(4.4, 8.2), 1.2, 1.2),
        new EllipseGeometry(new Point(6.8, 5.2), 1.2, 1.2),
        new EllipseGeometry(new Point(10.2, 5.2), 1.2, 1.2));

    private static readonly (string Title, CatPetSkin[] Skins)[] SkinCategories =
    {
        ("桌面伙伴", new[] { CatPetSkin.CompanionCat, CatPetSkin.CompanionRabbit, CatPetSkin.CompanionFox, CatPetSkin.CompanionPenguin, CatPetSkin.CompanionDeer }),
        ("像素伙伴", new[]
        {
            CatPetSkin.CompanionPixelBlue, CatPetSkin.CompanionPixelFlame, CatPetSkin.CompanionPixelDrop, CatPetSkin.CompanionPixelOwl,
            CatPetSkin.CompanionPixelSprout, CatPetSkin.CompanionPixelRock, CatPetSkin.CompanionPixelTv, CatPetSkin.CompanionPixelStack,
        }),
        ("毛毡玩偶", new[] { CatPetSkin.FeltBear, CatPetSkin.FeltBunny, CatPetSkin.FeltPenguin }),
    };

    private double _size = 120;
    private CatPetPosition _position = CatPetPosition.BottomRight;
    private CatPetSkin _skin = CatPetSkin.WhiteCat;
    private bool _lowSpec;
    private bool _paused;
    private bool _hiddenForever;
    private DateTime _hiddenUntil = DateTime.MinValue;
    private bool _closed;
    private bool _hovering;
    private double _lastActivity = Now;
    private int _lastCursorX = int.MinValue;
    private int _lastCursorY = int.MinValue;
    private int _lastTickMs = Environment.TickCount;

    private bool _customPosition;
    private double _customLeft;
    private double _customTop;
    private bool _pointerDown;
    private bool _dragging;
    private bool _suppressClick;
    private double _dragStartLeft;
    private double _dragStartTop;
    private double _dragCursorX;
    private double _dragCursorY;
    private readonly Random _rng = new();
    private CatPetWeather _weather = CatPetWeather.None;
    private int _periodSlot = -1;
    private double _nextAmbientAction;

    // 情绪与亲密度
    private int _intimacy;
    private DateTime? _lastFeedUtc;
    private DateTime? _lastInteractUtc;
    private readonly DateTime _createdUtc = DateTime.UtcNow;
    private CatPetMood _mood = CatPetMood.Calm;
    private double _nextMoodCheck;
    private double _lastMoodBubbleAt = -100;
    private bool _levelUp;

    // 自由漫步与主动找人
    private bool _walking;
    private double _walkTargetLeft;
    private double _walkTargetTop;
    private double _walkSpeed;
    private int _walkFacing = 1;
    private bool _walkApproach;
    private double _nextWanderAt;
    private double _lastUserInputAt;

    // 场景事件联动
    private bool _quiet;
    private bool _greeted;
    private double _greetingAt;
    private double _typingStartAt = -1;
    private double _lastKeyAt = -1;
    private DateTime _festivalDay = DateTime.MinValue;

    // 行为开关
    private bool _wanderEnabled = true;
    private bool _moodEnabled = true;
    private bool _propsEnabled = true;
    private bool _outfitsEnabled = true;
    private bool _idleActionsEnabled = true;
    private bool _sceneEventsEnabled = true;
    private bool _typingAnimationEnabled = true;

    private static readonly string[] CatPetLines = { "喵~", "蹭蹭~", "好舒服呀~", "最喜欢你了~", "再摸一下嘛~" };
    private static readonly string[] PetLines = { "好舒服呀~", "蹭蹭~", "最喜欢你了~", "再摸一下嘛~", "嘿嘿~" };
    private static readonly string[] CatSpeechLines = { "喵~", "今天也要加油哦~", "记得喝水休息呀", "陪我玩一会儿嘛~", "一起摸鱼吧~", "你在忙什么呀？" };
    private static readonly string[] SpeechLines = { "今天也要加油哦~", "记得喝水休息呀", "陪我玩一会儿嘛~", "一起摸鱼吧~", "你在忙什么呀？", "嘿嘿~" };
    private static readonly string[] CatNightLines = { "喵~ 天黑了，早点休息呀", "夜里凉，记得盖好被子~" };
    private static readonly string[] NightLines = { "天黑了，早点休息呀~", "夜里凉，记得加衣服~" };
    private static readonly string[] CatHungryLines = { "喵…肚子有点饿了，右键喂我嘛~", "想吃小鱼干了~" };
    private static readonly string[] HungryLines = { "肚子有点饿了，右键喂我嘛~", "有点饿啦~" };
    private static readonly string[] CatBoredLines = { "好无聊呀，陪我玩会儿嘛~", "喵~ 你在忙什么呀？看看我嘛" };
    private static readonly string[] BoredLines = { "好无聊呀，陪我玩会儿嘛~", "陪我玩一会儿嘛~" };
    private static readonly string[] CatLonelyLines = { "喵…你去哪儿啦，好想你呀", "别走开那么久嘛~" };
    private static readonly string[] LonelyLines = { "你去哪儿啦…好想你呀", "陪陪我嘛~" };
    private static readonly string[] CatSleepyLines = { "呼…有点困了…", "夜深了，早点休息呀~" };
    private static readonly string[] SleepyLines = { "呼…有点困了…", "夜深了，早点休息呀~" };

    private static readonly PetAction[] CalmActions =
    {
        PetAction.Stretch, PetAction.Groom, PetAction.EarFlick, PetAction.TailChase,
        PetAction.Roll, PetAction.Sneeze, PetAction.Scratch, PetAction.LookAround,
    };
    private static readonly PetAction[] BoredActions =
    {
        PetAction.TailChase, PetAction.Roll, PetAction.LookAround, PetAction.Scratch,
        PetAction.Stretch, PetAction.Sneeze,
    };
    private static readonly PetAction[] HappyActions =
    {
        PetAction.Roll, PetAction.TailChase, PetAction.Groom, PetAction.EarFlick, PetAction.LookAround,
    };
    private static readonly PetAction[] LowEnergyActions =
    {
        PetAction.Stretch, PetAction.Groom, PetAction.EarFlick, PetAction.LookAround,
    };

    private static readonly Dictionary<string, CatPetFestival> FestivalOutfits = new()
    {
        ["2024-02-10"] = CatPetFestival.SpringFestival,
        ["2025-01-29"] = CatPetFestival.SpringFestival,
        ["2026-02-17"] = CatPetFestival.SpringFestival,
        ["2027-02-06"] = CatPetFestival.SpringFestival,
        ["2028-01-26"] = CatPetFestival.SpringFestival,
        ["2029-02-13"] = CatPetFestival.SpringFestival,
        ["2030-02-03"] = CatPetFestival.SpringFestival,
        ["2024-09-17"] = CatPetFestival.MidAutumn,
        ["2025-10-06"] = CatPetFestival.MidAutumn,
        ["2026-09-25"] = CatPetFestival.MidAutumn,
        ["2027-09-15"] = CatPetFestival.MidAutumn,
        ["2028-10-03"] = CatPetFestival.MidAutumn,
        ["2029-09-22"] = CatPetFestival.MidAutumn,
        ["2030-09-12"] = CatPetFestival.MidAutumn,
    };

    /// <summary>拖动结束后通知新位置(DIP)。</summary>
    public event Action<double, double>? PositionChanged;

    /// <summary>右键菜单请求回到设置的角落位置。</summary>
    public event Action? ResetPositionRequested;

    /// <summary>互动后通知亲密度、喂食时间与互动时间,用于持久化。</summary>
    public event Action<int, DateTime?, DateTime?>? StatsChanged;

    /// <summary>右键菜单更换宠物外观。</summary>
    public event Action<CatPetSkin>? SkinChangeRequested;

    private static double Now => Environment.TickCount64 / 1000.0;

    public CatPetWindow()
    {
        WindowStyle = WindowStyle.None;
        AllowsTransparency = true;
        Background = Brushes.Transparent;
        ResizeMode = ResizeMode.NoResize;
        ShowInTaskbar = false;
        ShowActivated = false;
        Focusable = false;
        Topmost = true;
        WindowStartupLocation = WindowStartupLocation.Manual;
        Content = _view;

        var menuStyles = new ResourceDictionary
        {
            Source = new Uri("/Glimmer;component/Windows/MenuStyles.xaml", UriKind.Relative)
        };
        _menu.Resources.MergedDictionaries.Add(menuStyles);
        if (menuStyles[typeof(ContextMenu)] is Style menuStyle) _menu.Style = menuStyle;
        Style? itemStyle = menuStyles[typeof(MenuItem)] as Style;
        Style? separatorStyle = menuStyles[typeof(Separator)] as Style;

        _headerTitle.FontSize = 13;
        _headerTitle.FontWeight = FontWeights.SemiBold;
        _headerTitle.SetResourceReference(TextBlock.ForegroundProperty, "MenuText");
        var headerHint = new TextBlock
        {
            Text = "左键摸头 · 双击对话 · 拖动摆放",
            FontSize = 10.5,
            Margin = new Thickness(0, 2, 0, 0),
        };
        headerHint.SetResourceReference(TextBlock.ForegroundProperty, "MenuMuted");
        _headerStats.FontSize = 10.5;
        _headerStats.Margin = new Thickness(0, 2, 0, 0);
        _headerStats.SetResourceReference(TextBlock.ForegroundProperty, "MenuMuted");
        var headerPanel = new StackPanel();
        headerPanel.Children.Add(_headerTitle);
        headerPanel.Children.Add(headerHint);
        headerPanel.Children.Add(_headerStats);
        _headerItem = new MenuItem
        {
            Header = headerPanel,
            Icon = MakeIcon(PawGeometry, fill: true),
            IsHitTestVisible = false,
            Focusable = false,
            Padding = new Thickness(10, 6, 10, 8),
        };

        _feedItem = new MenuItem { Header = "喂食", Icon = MakeFishIcon(), Cursor = Cursors.Hand };
        _feedItem.Click += (_, _) =>
        {
            _lastFeedUtc = DateTime.UtcNow;
            RegisterInteraction(2);
            _view.Feed();
            if (_levelUp)
            {
                _levelUp = false;
                _view.Say($"亲密度升到 Lv.{1 + _intimacy / 20} 啦！谢谢你~");
            }
            else
            {
                _view.Say("好吃！谢谢你~");
            }
            Wake();
        };

        var resetItem = new MenuItem { Header = "回到默认位置", Icon = MakeIcon(HomeGeometry, fill: false), Cursor = Cursors.Hand };
        resetItem.Click += (_, _) =>
        {
            if (ResetPositionRequested != null)
            {
                ResetPositionRequested();
            }
            else
            {
                _customPosition = false;
                ApplyBounds();
            }
            _view.Say("回到角落啦~");
            Wake();
        };

        _pauseItem = new MenuItem { Header = "暂停动画", Cursor = Cursors.Hand };
        _pauseItem.Click += (_, _) => SetPaused(!_paused);
        UpdatePauseIcon();

        var hide30 = new MenuItem { Header = "隐藏 30 分钟", Icon = MakeIcon(ClockGeometry, fill: false), Cursor = Cursors.Hand };
        hide30.Click += (_, _) =>
        {
            _hiddenUntil = DateTime.Now.AddMinutes(30);
            Hide();
        };

        var hideForever = new MenuItem { Header = "隐藏宠物（在设置中重新开启）", Icon = MakeIcon(EyeOffGeometry, fill: false), Cursor = Cursors.Hand };
        hideForever.Click += (_, _) =>
        {
            _hiddenForever = true;
            Hide();
        };

        var skinRoot = new MenuItem { Header = "更换外观", Icon = MakeIcon(PaletteGeometry, fill: true), Cursor = Cursors.Hand };
        foreach (var (title, skins) in SkinCategories)
        {
            var category = new MenuItem { Header = title, Cursor = Cursors.Hand };
            if (itemStyle != null) category.Style = itemStyle;
            foreach (CatPetSkin s in skins)
            {
                CatPetSkin skin = s;
                var item = new MenuItem { Header = SkinDisplayName(skin), IsCheckable = true, Cursor = Cursors.Hand };
                if (itemStyle != null) item.Style = itemStyle;
                item.Click += (_, _) =>
                {
                    if (_skin == skin) return;
                    SkinChangeRequested?.Invoke(skin);
                    _view.Say($"换成{SkinDisplayName(skin)}啦~");
                    Wake();
                };
                _skinMenuItems.Add((item, skin));
                category.Items.Add(item);
            }
            skinRoot.Items.Add(category);
        }
        if (itemStyle != null) skinRoot.Style = itemStyle;

        var items = new List<MenuItem> { _headerItem, _feedItem, skinRoot, resetItem, _pauseItem, hide30, hideForever };
        if (itemStyle != null)
        {
            foreach (MenuItem item in items) item.Style = itemStyle;
        }

        var separator = new Separator();
        if (separatorStyle != null) separator.Style = separatorStyle;

        _menu.Placement = PlacementMode.MousePoint;
        _menu.Items.Add(_headerItem);
        _menu.Items.Add(separator);
        _menu.Items.Add(_feedItem);
        _menu.Items.Add(skinRoot);
        _menu.Items.Add(resetItem);
        _menu.Items.Add(_pauseItem);
        _menu.Items.Add(hide30);
        _menu.Items.Add(hideForever);

        SourceInitialized += (_, _) =>
        {
            IntPtr hwnd = new WindowInteropHelper(this).Handle;
            int exStyle = NativeMethods.GetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE);
            exStyle |= NativeMethods.WS_EX_TOOLWINDOW | NativeMethods.WS_EX_NOACTIVATE;
            NativeMethods.SetWindowLong(hwnd, NativeMethods.GWL_EXSTYLE, exStyle);
        };

        MouseEnter += (_, _) =>
        {
            _hovering = true;
            if (_walking) StopWalking();
            _view.HoverTarget = 0.35;
            Wake();
        };
        MouseLeave += (_, _) =>
        {
            _hovering = false;
            _view.HoverTarget = 1.0;
            Wake();
        };
        MouseLeftButtonDown += OnLeftDown;
        MouseMove += OnLeftMove;
        MouseLeftButtonUp += OnLeftUp;
        LostMouseCapture += OnLostCapture;
        MouseRightButtonUp += OnRightClick;

        _timer.Tick += (_, _) => OnTick();
        Loaded += (_, _) =>
        {
            ApplyBounds();
            _timer.Start();
        };
        Closed += (_, _) =>
        {
            _closed = true;
            _timer.Stop();
        };
    }

    public void ApplyConfig(double size, CatPetPosition position, bool showKeyNames, bool lowSpec, CatPetSkin skin,
        bool customPosition, double customLeft, double customTop, UiTheme uiTheme,
        int intimacy, DateTime? lastFeedUtc, DateTime? lastInteractUtc,
        bool wanderEnabled, bool moodEnabled, bool propsEnabled, bool outfitsEnabled,
        bool idleActionsEnabled, bool sceneEventsEnabled, bool typingAnimationEnabled)
    {
        if (_closed) return;

        StopWalking();
        _size = Math.Clamp(size, 20, 220);
        _position = position;
        _skin = skin;
        _lowSpec = lowSpec;
        _customPosition = customPosition;
        _customLeft = customLeft;
        _customTop = customTop;
        _intimacy = Math.Clamp(intimacy, 0, 999);
        _lastFeedUtc = lastFeedUtc;
        _lastInteractUtc = lastInteractUtc;
        _wanderEnabled = wanderEnabled;
        _moodEnabled = moodEnabled;
        _propsEnabled = propsEnabled;
        _outfitsEnabled = outfitsEnabled;
        _idleActionsEnabled = idleActionsEnabled;
        _sceneEventsEnabled = sceneEventsEnabled;
        _typingAnimationEnabled = typingAnimationEnabled;
        if (!_wanderEnabled) StopWalking();
        if (!_sceneEventsEnabled)
        {
            _greetingAt = 0;
            if (_quiet)
            {
                _quiet = false;
                _view.StopDoze();
            }
        }
        _view.ShowTypingAnimation = _typingAnimationEnabled;
        _view.ShowMood = _moodEnabled;
        _view.ShowProps = _propsEnabled;
        _view.ShowFestivalWeather = _outfitsEnabled;
        _view.ShowKeyNames = showKeyNames;
        _view.Skin = skin;
        ApplyMenuPalette(uiTheme);
        _periodSlot = CurrentTimeSlot();
        _view.Period = (PetTimePeriod)_periodSlot;
        _festivalDay = DateTime.Today;
        _view.Festival = _outfitsEnabled ? CurrentFestival() : CatPetFestival.None;
        _view.Weather = _outfitsEnabled ? _weather : CatPetWeather.None;
        _nextAmbientAction = Now + _rng.Next(16, 32);
        _nextWanderAt = Now + _rng.Next(22, 45);
        _nextMoodCheck = Now + 2;
        _lastUserInputAt = Now;
        if (!_moodEnabled)
        {
            _mood = CatPetMood.Calm;
            _view.Mood = CatPetMood.Calm;
            _levelUp = false;
        }
        else
        {
            RefreshMood(silent: true);
        }
        UpdateHeaderTitle();
        ApplyBounds();
        UpdateTimerInterval();

        if (!_hiddenForever && DateTime.Now >= _hiddenUntil && !IsVisible)
        {
            Show();
            if (!_greeted)
            {
                _greeted = true;
                if (_sceneEventsEnabled) _greetingAt = Now + 1.6;
            }
            Wake();
        }
    }

    public void HandleKey(int vk)
    {
        if (_closed || _paused || _quiet || _hiddenForever || DateTime.Now < _hiddenUntil || !IsVisible) return;
        if (IsIgnoredKey(vk)) return;

        _lastTickMs = Environment.TickCount;
        double now = Now;
        _lastUserInputAt = now;
        if (_typingStartAt < 0 || now - _lastKeyAt > 150) _typingStartAt = now;
        _lastKeyAt = now;
        _view.PressKey(KeyLabel(vk), vk);
        Wake();
    }

    private void SetPaused(bool paused)
    {
        _paused = paused;
        if (paused) StopWalking();
        _view.Paused = paused;
        _pauseItem.Header = paused ? "继续动画" : "暂停动画";
        UpdatePauseIcon();
        UpdateTimerInterval();
        Wake();
    }

    private void OnRightClick(object sender, MouseButtonEventArgs e)
    {
        _pauseItem.Header = _paused ? "继续动画" : "暂停动画";
        foreach ((MenuItem item, CatPetSkin skin) in _skinMenuItems)
            item.IsChecked = skin == _skin;
        _menu.IsOpen = true;
        e.Handled = true;
    }

    private void OnLeftDown(object sender, MouseButtonEventArgs e)
    {
        if (_closed || _hiddenForever) return;

        if (e.ClickCount >= 2)
        {
            _suppressClick = true;
            StopWalking();
            RegisterInteraction(1);
            _view.Pet();
            _view.Say(PickPetLine(doubleClick: true));
            Wake();
            e.Handled = true;
            return;
        }

        if (!NativeMethods.GetCursorPos(out POINT point)) return;
        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        _dragCursorX = point.X / dpi.DpiScaleX;
        _dragCursorY = point.Y / dpi.DpiScaleY;
        _dragStartLeft = Left;
        _dragStartTop = Top;
        _pointerDown = true;
        _dragging = false;
        _suppressClick = false;
        CaptureMouse();
        e.Handled = true;
    }

    private void OnLeftMove(object sender, MouseEventArgs e)
    {
        if (!_pointerDown || _closed) return;
        if (!NativeMethods.GetCursorPos(out POINT point)) return;

        DpiScale dpi = VisualTreeHelper.GetDpi(this);
        double cx = point.X / dpi.DpiScaleX;
        double cy = point.Y / dpi.DpiScaleY;
        double dx = cx - _dragCursorX;
        double dy = cy - _dragCursorY;
        if (!_dragging)
        {
            if (dx * dx + dy * dy < 16) return;
            StopWalking();
            _dragging = true;
            _view.Dragging = true;
            _view.Say("放我下来~");
            Cursor = Cursors.SizeAll;
        }

        Rect area = SystemParameters.WorkArea;
        Left = Math.Clamp(_dragStartLeft + dx, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(_dragStartTop + dy, area.Top, Math.Max(area.Top, area.Bottom - Height));
        Wake();
        e.Handled = true;
    }

    private void OnLeftUp(object sender, MouseButtonEventArgs e)
    {
        if (_suppressClick)
        {
            _suppressClick = false;
            return;
        }
        if (!_pointerDown) return;

        _pointerDown = false;
        ReleaseMouseCapture();
        Cursor = Cursors.Arrow;
        if (_dragging)
        {
            _dragging = false;
            _view.Dragging = false;
            ClampToWorkArea();
            _customPosition = true;
            _customLeft = Left;
            _customTop = Top;
            _lastInteractUtc = DateTime.UtcNow;
            StatsChanged?.Invoke(_intimacy, _lastFeedUtc, _lastInteractUtc);
            PositionChanged?.Invoke(Left, Top);
            _nextWanderAt = Now + _rng.Next(25, 50);
            _view.Say("这里也不错~");
        }
        else
        {
            RegisterInteraction(1);
            _view.Pet();
            _view.Say(PickPetLine(doubleClick: false));
        }
        Wake();
        e.Handled = true;
    }

    private void OnLostCapture(object sender, MouseEventArgs e)
    {
        if (!_pointerDown) return;
        _pointerDown = false;
        Cursor = Cursors.Arrow;
        if (_dragging)
        {
            _dragging = false;
            _view.Dragging = false;
            ClampToWorkArea();
            _customPosition = true;
            _customLeft = Left;
            _customTop = Top;
            _lastInteractUtc = DateTime.UtcNow;
            StatsChanged?.Invoke(_intimacy, _lastFeedUtc, _lastInteractUtc);
            PositionChanged?.Invoke(Left, Top);
            _nextWanderAt = Now + _rng.Next(25, 50);
        }
        Wake();
    }

    private bool IsCatSkin => _skin is CatPetSkin.WhiteCat or CatPetSkin.BongoCat or CatPetSkin.PixelCat
        or CatPetSkin.KuroBlack or CatPetSkin.KuroOrangeWhite or CatPetSkin.KuroShorthair or CatPetSkin.KuroSiamese
        or CatPetSkin.CloudCat or CatPetSkin.CreamCat or CatPetSkin.CompanionCat;

    private string PickPetLine(bool doubleClick)
    {
        if (doubleClick)
        {
            string[] petLines = IsCatSkin ? CatPetLines : PetLines;
            return petLines[_rng.Next(petLines.Length)];
        }
        if (_moodEnabled && _levelUp)
        {
            _levelUp = false;
            return $"亲密度升到 Lv.{1 + _intimacy / 20} 啦！更喜欢你了~";
        }
        string[]? moodLines = _moodEnabled ? _mood switch
        {
            CatPetMood.Hungry => IsCatSkin ? CatHungryLines : HungryLines,
            CatPetMood.Bored => IsCatSkin ? CatBoredLines : BoredLines,
            CatPetMood.Lonely => IsCatSkin ? CatLonelyLines : LonelyLines,
            CatPetMood.Sleepy => IsCatSkin ? CatSleepyLines : SleepyLines,
            _ => null,
        } : null;
        if (_moodEnabled && moodLines != null && _rng.Next(100) < 35) return moodLines[_rng.Next(moodLines.Length)];
        string[] lines = IsCatSkin ? CatSpeechLines : SpeechLines;
        return lines[_rng.Next(lines.Length)];
    }

    private void RegisterInteraction(int intimacyDelta)
    {
        if (!_moodEnabled)
        {
            _levelUp = false;
            _lastInteractUtc = DateTime.UtcNow;
            StatsChanged?.Invoke(_intimacy, _lastFeedUtc, _lastInteractUtc);
            return;
        }
        int before = _intimacy;
        _intimacy = Math.Clamp(_intimacy + intimacyDelta, 0, 999);
        _lastInteractUtc = DateTime.UtcNow;
        _levelUp = before / 20 != _intimacy / 20;
        RefreshMood(silent: true);
        StatsChanged?.Invoke(_intimacy, _lastFeedUtc, _lastInteractUtc);
    }

    private CatPetMood ComputeMood()
    {
        DateTime now = DateTime.UtcNow;
        DateTime? lastInteract = _lastInteractUtc;
        if (lastInteract.HasValue && now - lastInteract.Value < TimeSpan.FromMinutes(3)) return CatPetMood.Happy;
        DateTime lastFeed = _lastFeedUtc ?? _createdUtc;
        if (now - lastFeed > TimeSpan.FromHours(8)) return CatPetMood.Hungry;
        int hour = DateTime.Now.Hour;
        if (hour >= 23 || hour < 6) return CatPetMood.Sleepy;
        DateTime baseline = lastInteract ?? _createdUtc;
        if (now - baseline > TimeSpan.FromMinutes(90)) return CatPetMood.Lonely;
        if (now - baseline > TimeSpan.FromMinutes(20)) return CatPetMood.Bored;
        return CatPetMood.Calm;
    }

    private void RefreshMood(bool silent = false)
    {
        if (!_moodEnabled) return;
        CatPetMood mood = ComputeMood();
        if (mood != _mood)
        {
            _mood = mood;
            _view.Mood = mood;
        }
        UpdateHeaderTitle();
        if (!silent && !_quiet && _view.IsIdleCalm && Now - _lastMoodBubbleAt > 25)
        {
            string? line = mood switch
            {
                CatPetMood.Hungry => "肚子有点饿了~ 右键可以喂我哦",
                CatPetMood.Lonely => "你去哪儿啦…有点想你",
                CatPetMood.Bored => "好无聊呀，陪我玩会儿嘛~",
                CatPetMood.Sleepy => "夜深了，有点困…",
                _ => null,
            };
            if (line != null)
            {
                _lastMoodBubbleAt = Now;
                _view.Say(line);
            }
        }
    }

    private void UpdateHeaderTitle()
    {
        _headerTitle.Text = SkinDisplayName(_skin);
        if (!_moodEnabled)
        {
            _headerStats.Text = string.Empty;
            _headerStats.Visibility = Visibility.Collapsed;
            _feedItem.Header = "喂食";
            return;
        }
        _headerStats.Visibility = Visibility.Visible;
        int level = 1 + _intimacy / 20;
        int progress = _intimacy % 20;
        _headerStats.Text = $"心情：{MoodName(_mood)} · 亲密度 Lv.{level}（{progress}/20）";
        _feedItem.Header = _mood == CatPetMood.Hungry ? "喂食（它饿了）" : "喂食";
    }

    private static string MoodName(CatPetMood mood) => mood switch
    {
        CatPetMood.Happy => "开心",
        CatPetMood.Bored => "无聊",
        CatPetMood.Lonely => "想你",
        CatPetMood.Sleepy => "犯困",
        CatPetMood.Hungry => "饿了",
        _ => "悠闲",
    };

    private void ClampToWorkArea()
    {
        Rect area = SystemParameters.WorkArea;
        Left = Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width));
        Top = Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height));
    }

    private void UpdatePauseIcon()
    {
        _pauseItem.Icon = MakeIcon(_paused ? PlayGeometry : PauseGeometry, fill: true);
    }

    private void ApplyMenuPalette(UiTheme theme)
    {
        if (_menuTheme == theme) return;
        _menuTheme = theme;
        UiPalette p = UiPaletteCatalog.Get(theme);
        void Set(string key, string hex)
        {
            var brush = new SolidColorBrush((Color)ColorConverter.ConvertFromString(hex));
            brush.Freeze();
            _menu.Resources[key] = brush;
        }
        Set("MenuSurface", p.Card);
        Set("MenuBorder", p.ChipLine);
        Set("MenuText", p.Text);
        Set("MenuMuted", p.SubText);
        Set("MenuAccent", p.Accent);
        Set("MenuHover", p.ChipHover);
        Set("MenuLine", p.Line);
    }

    private static string SkinDisplayName(CatPetSkin skin) => skin switch
    {
        CatPetSkin.Rabbit => "小兔",
        CatPetSkin.Shiba => "小柴犬",
        CatPetSkin.Fox => "小狐狸",
        CatPetSkin.RedPanda => "小熊猫",
        CatPetSkin.Penguin => "小企鹅",
        CatPetSkin.Dino => "小恐龙",
        CatPetSkin.Hamster => "小仓鼠",
        CatPetSkin.BongoCat => "Bongo 奶牛猫",
        CatPetSkin.KuroBlack => "Kuro 小黑猫",
        CatPetSkin.KuroOrangeWhite => "Kuro 橘白猫",
        CatPetSkin.KuroShorthair => "Kuro 美短",
        CatPetSkin.KuroSiamese => "Kuro 暹罗猫",
        CatPetSkin.PixelCat => "蓝灰猫",
        CatPetSkin.CloudCat => "云朵白猫",
        CatPetSkin.CreamCat => "奶油橘猫",
        CatPetSkin.StarSprite => "星愿小精灵",
        CatPetSkin.LopBunny => "棉花糖垂耳兔",
        CatPetSkin.PixelFox => "像素小狐狸",
        CatPetSkin.PixelPenguin => "像素小企鹅",
        CatPetSkin.PixelDino => "像素小恐龙",
        CatPetSkin.PixelOtter => "像素小水獭",
        CatPetSkin.KawaiiShiba => "日系小柴犬",
        CatPetSkin.KawaiiRabbit => "日系小白兔",
        CatPetSkin.KawaiiPenguin => "日系小企鹅",
        CatPetSkin.KawaiiOrangeCat => "日系小橘猫",
        CatPetSkin.LineDog => "线条小狗",
        CatPetSkin.LineCat => "线条小猫",
        CatPetSkin.LineBunny => "线条小兔",
        CatPetSkin.LineBear => "线条小熊",
        CatPetSkin.MochiSeal => "团子小海豹",
        CatPetSkin.MochiCat => "团子小猫",
        CatPetSkin.MochiPenguin => "团子小企鹅",
        CatPetSkin.MochiHamster => "团子小仓鼠",
        CatPetSkin.GummyBunny => "果冻小兔",
        CatPetSkin.GummyBear => "果冻小熊",
        CatPetSkin.GummyCat => "果冻小猫",
        CatPetSkin.GummyFrog => "果冻小青蛙",
        CatPetSkin.VintageCat => "复古小猫",
        CatPetSkin.VintageDog => "复古小狗",
        CatPetSkin.VintageDuck => "复古小鸭",
        CatPetSkin.VintageBunny => "复古小兔",
        CatPetSkin.CompanionCat => "悠闲小橘猫",
        CatPetSkin.CompanionRabbit => "棉花糖小兔",
        CatPetSkin.CompanionFox => "枫糖小狐狸",
        CatPetSkin.CompanionPenguin => "摇摇小企鹅",
        CatPetSkin.CompanionDeer => "布丁小鹿",
        CatPetSkin.CompanionPixelBlue => "蓝帽小助手",
        CatPetSkin.CompanionPixelFlame => "火苗小精灵",
        CatPetSkin.CompanionPixelDrop => "水滴小精灵",
        CatPetSkin.CompanionPixelOwl => "博士猫头鹰",
        CatPetSkin.CompanionPixelSprout => "嫩芽小精灵",
        CatPetSkin.CompanionPixelRock => "岩石小精灵",
        CatPetSkin.CompanionPixelTv => "蓝屏小电视",
        CatPetSkin.CompanionPixelStack => "叠叠小机器人",
        CatPetSkin.FeltBear => "毛毡小熊",
        CatPetSkin.FeltBunny => "毛毡垂耳兔",
        CatPetSkin.FeltPenguin => "毛毡小企鹅",
        _ => "悠闲小橘猫",
    };

    private static Geometry MakeGeometryGroup(params Geometry[] geometries)
    {
        var group = new GeometryGroup();
        foreach (Geometry geometry in geometries) group.Children.Add(geometry);
        group.Freeze();
        return group;
    }

    private static Path MakeIcon(Geometry geometry, bool fill, double thickness = 1.5)
    {
        var path = new Path
        {
            Data = geometry,
            Width = 16,
            Height = 16,
            Stretch = Stretch.None,
            SnapsToDevicePixels = true,
        };
        if (fill)
        {
            path.SetResourceReference(Shape.FillProperty, "MenuAccent");
        }
        else
        {
            path.SetResourceReference(Shape.StrokeProperty, "MenuAccent");
            path.StrokeThickness = thickness;
            path.StrokeStartLineCap = PenLineCap.Round;
            path.StrokeEndLineCap = PenLineCap.Round;
            path.StrokeLineJoin = PenLineJoin.Round;
        }
        return path;
    }

    private static UIElement MakeFishIcon()
    {
        var grid = new Grid { Width = 16, Height = 16 };
        grid.Children.Add(MakeIcon(FishGeometry, fill: true));
        var eye = new Path
        {
            Data = new EllipseGeometry(new Point(5.2, 7.5), 0.95, 0.95),
            Width = 16,
            Height = 16,
            Stretch = Stretch.None,
        };
        eye.SetResourceReference(Shape.FillProperty, "MenuSurface");
        grid.Children.Add(eye);
        return grid;
    }

    private void ApplyBounds()
    {
        if (_skin is CatPetSkin.CloudCat or CatPetSkin.CreamCat or CatPetSkin.StarSprite or CatPetSkin.LopBunny
            or CatPetSkin.PixelFox or CatPetSkin.PixelPenguin or CatPetSkin.PixelDino or CatPetSkin.PixelOtter
            or CatPetSkin.KawaiiShiba or CatPetSkin.KawaiiRabbit or CatPetSkin.KawaiiPenguin or CatPetSkin.KawaiiOrangeCat
            or CatPetSkin.LineDog or CatPetSkin.LineCat or CatPetSkin.LineBunny or CatPetSkin.LineBear
            or CatPetSkin.MochiSeal or CatPetSkin.MochiCat or CatPetSkin.MochiPenguin or CatPetSkin.MochiHamster
            or CatPetSkin.GummyBunny or CatPetSkin.GummyBear or CatPetSkin.GummyCat or CatPetSkin.GummyFrog
            or CatPetSkin.VintageCat or CatPetSkin.VintageDog or CatPetSkin.VintageDuck or CatPetSkin.VintageBunny)
        {
            Width = _size * 1.25;
            Height = Width;
        }
        else
        {
            Width = _size;
            Height = _size * 1.25;
        }
        Rect area = SystemParameters.WorkArea;
        if (_customPosition)
        {
            Left = Math.Clamp(_customLeft, area.Left, Math.Max(area.Left, area.Right - Width));
            Top = Math.Clamp(_customTop, area.Top, Math.Max(area.Top, area.Bottom - Height));
            return;
        }
        const double margin = 12;
        double left = _position is CatPetPosition.BottomLeft or CatPetPosition.TopLeft
            ? area.Left + margin
            : area.Right - Width - margin;
        double top = _position is CatPetPosition.TopLeft or CatPetPosition.TopRight
            ? area.Top + margin
            : area.Bottom - Height - 2;
        Left = left;
        Top = top;
    }

    private void Wake()
    {
        _lastActivity = Now;
        UpdateTimerInterval();
    }

    /// <summary>更新天气联动状态(下雨撑伞、下雪围围巾、打雷吓一跳)。</summary>
    public void SetWeather(CatPetWeather weather)
    {
        if (_closed || _weather == weather) return;
        _weather = weather;
        _view.Weather = _outfitsEnabled ? weather : CatPetWeather.None;
        if (!_outfitsEnabled) return;
        if (weather == CatPetWeather.Thunder)
        {
            StopWalking();
            _view.PlayAction(PetAction.Startle);
            _view.Say("打雷啦，吓我一跳！");
        }
        else if (weather == CatPetWeather.Rain) _view.Say("下雨啦，记得带伞哦~");
        else if (weather == CatPetWeather.Snow) _view.Say("下雪啦，围好围巾~");
        Wake();
    }

    /// <summary>全屏游戏/看视频或锁屏时安静趴下,恢复后打招呼。</summary>
    public void SetQuiet(bool quiet)
    {
        if (_closed || _quiet == quiet) return;
        if (!_sceneEventsEnabled) return;
        _quiet = quiet;
        if (quiet)
        {
            StopWalking();
            _view.Doze();
        }
        else
        {
            _view.Yawn();
            _view.Say("欢迎回来~");
            _greetingAt = 0;
            _nextWanderAt = Now + _rng.Next(20, 40);
            _lastMoodBubbleAt = Now;
            _lastUserInputAt = Now;
            Wake();
        }
    }

    private void StopWalking()
    {
        if (!_walking) return;
        _walking = false;
        _walkApproach = false;
        _view.Walking = false;
    }

    private bool StartWanderOrApproach()
    {
        if (!_wanderEnabled || _quiet || _paused || _dragging || _hovering || _walking) return false;
        Rect area = SystemParameters.WorkArea;
        double maxLeft = Math.Max(area.Left, area.Right - Width);
        double maxTop = Math.Max(area.Top, area.Bottom - Height);

        // 主人长时间没动,主动走到鼠标附近陪伴
        if (Now - _lastUserInputAt > 75 && NativeMethods.GetCursorPos(out POINT pt))
        {
            DpiScale dpi = VisualTreeHelper.GetDpi(this);
            double cx = pt.X / dpi.DpiScaleX;
            double cy = pt.Y / dpi.DpiScaleY;
            double petCx = Left + Width * 0.5;
            double petCy = Top + Height * 0.65;
            double dist = Math.Sqrt((cx - petCx) * (cx - petCx) + (cy - petCy) * (cy - petCy));
            if (dist > Math.Max(180, Width * 1.4))
            {
                double side = cx >= petCx ? -1 : 1;
                double targetLeft = Math.Clamp(cx + side * Width * 0.85 - Width * 0.5, area.Left, maxLeft);
                double targetTop = Math.Clamp(cy - Height * 0.55, area.Top, maxTop);
                _walkTargetLeft = targetLeft;
                _walkTargetTop = targetTop;
                _walkSpeed = 88;
                _walkApproach = true;
                _walkFacing = targetLeft >= Left ? 1 : -1;
                _walking = true;
                _view.Facing = _walkFacing;
                _view.Walking = true;
                return true;
            }
        }

        // 自由漫步:在当前高度左右溜达一小段
        double range = Math.Clamp(Width * 1.8, 140, 320);
        double step = (_rng.Next(2) == 0 ? -1 : 1) * (_rng.NextDouble() * range + 70);
        double wanderLeft = Math.Clamp(Left + step, area.Left, maxLeft);
        if (Math.Abs(wanderLeft - Left) < 30)
            wanderLeft = Math.Clamp(Left - step, area.Left, maxLeft);
        if (Math.Abs(wanderLeft - Left) < 30) return false;

        _walkTargetLeft = wanderLeft;
        _walkTargetTop = Math.Clamp(Top, area.Top, maxTop);
        _walkSpeed = 48;
        _walkApproach = false;
        _walkFacing = wanderLeft >= Left ? 1 : -1;
        _walking = true;
        _view.Facing = _walkFacing;
        _view.Walking = true;
        return true;
    }

    private void UpdateWalking(double dt)
    {
        if (!_walking) return;
        double remainingX = _walkTargetLeft - Left;
        double remainingY = _walkTargetTop - Top;
        double dist = Math.Sqrt(remainingX * remainingX + remainingY * remainingY);
        double step = _walkSpeed * dt;
        if (dist <= step || dist < 0.5)
        {
            Left = _walkTargetLeft;
            Top = _walkTargetTop;
            bool wasApproach = _walkApproach;
            _walking = false;
            _walkApproach = false;
            _view.Walking = false;
            _customPosition = true;
            _customLeft = Left;
            _customTop = Top;
            PositionChanged?.Invoke(Left, Top);
            if (wasApproach)
            {
                _view.Say(PickApproachLine());
                _nextWanderAt = Now + _rng.Next(45, 90);
            }
            else
            {
                _nextWanderAt = Now + _rng.Next(26, 55);
            }
        }
        else
        {
            double ratio = step / dist;
            Left += remainingX * ratio;
            Top += remainingY * ratio;
        }
        Wake();
    }

    private string PickApproachLine()
    {
        string[] lines = IsCatSkin
            ? new[] { "喵~ 我来陪你啦", "在你旁边待着~", "你不动，我就过来找你啦~" }
            : new[] { "我来陪你啦~", "在你旁边待着~", "你不动，我就过来找你啦~" };
        return lines[_rng.Next(lines.Length)];
    }

    private string BuildGreeting()
    {
        int hour = DateTime.Now.Hour;
        string baseLine = hour switch
        {
            >= 5 and < 9 => "早上好呀~ 新的一天也要元气满满！",
            >= 9 and < 12 => "上午好~ 记得喝口水哦",
            >= 12 and < 14 => "中午好~ 吃饱了休息一下吧",
            >= 14 and < 18 => "下午好~ 我在这儿陪你呢",
            >= 18 and < 23 => "晚上好~ 辛苦啦，放松一下吧",
            _ => "夜深啦，早点休息哦~",
        };
        string festival = (_outfitsEnabled ? CurrentFestival() : CatPetFestival.None) switch
        {
            CatPetFestival.Christmas => "圣诞快乐！",
            CatPetFestival.SpringFestival => "新春快乐，万事顺意！",
            CatPetFestival.MidAutumn => "中秋快乐，记得吃月饼哦~",
            _ => string.Empty,
        };
        return festival.Length > 0 ? festival + " " + baseLine : baseLine;
    }

    private static CatPetFestival CurrentFestival()
    {
        DateTime today = DateTime.Today;
        if (FestivalOutfits.TryGetValue(today.AddDays(-1).ToString("yyyy-MM-dd"), out CatPetFestival eve) &&
            eve == CatPetFestival.SpringFestival)
            return eve;
        if (FestivalOutfits.TryGetValue(today.ToString("yyyy-MM-dd"), out CatPetFestival exact))
            return exact;
        for (int offset = 1; offset <= 6; offset++)
        {
            if (FestivalOutfits.TryGetValue(today.AddDays(offset).ToString("yyyy-MM-dd"), out CatPetFestival next) &&
                next == CatPetFestival.SpringFestival)
                return next;
        }
        if ((today.Month == 12 && today.Day >= 20) || (today.Month == 1 && today.Day <= 3))
            return CatPetFestival.Christmas;
        return CatPetFestival.None;
    }

    private void TriggerAmbientAction(int slot)
    {
        if (slot == 2 && DateTime.Now.Hour is >= 12 and < 14 && _rng.Next(100) < 55)
        {
            _view.Doze();
            Wake();
            return;
        }
        if (slot == 1 && _rng.Next(100) < 35)
        {
            _view.Yawn();
            _view.Say("哈~欠~");
            Wake();
            return;
        }
        if (slot == 3 && _rng.Next(100) < 25)
        {
            _view.Say(PickNightLine());
            Wake();
            return;
        }
        if (_mood == CatPetMood.Sleepy && _rng.Next(100) < 50)
        {
            _view.Doze();
            Wake();
            return;
        }

        PetAction[] pool = _mood switch
        {
            CatPetMood.Happy => HappyActions,
            CatPetMood.Bored or CatPetMood.Lonely => BoredActions,
            CatPetMood.Sleepy or CatPetMood.Hungry => LowEnergyActions,
            _ => CalmActions,
        };
        PetAction action = pool[_rng.Next(pool.Length)];
        _view.PlayAction(action);
        string? line = action switch
        {
            PetAction.Sneeze => "阿嚏！",
            PetAction.Stretch => _rng.Next(2) == 0 ? "伸个懒腰~" : null,
            PetAction.Groom => _rng.Next(3) == 0 ? "洗洗脸~" : null,
            PetAction.Roll => _rng.Next(3) == 0 ? "打个滚~" : null,
            _ => null,
        };
        if (line != null) _view.Say(line);
        Wake();
    }

    private static int CurrentTimeSlot()
    {
        int hour = DateTime.Now.Hour;
        if (hour >= 5 && hour < 12) return 1;
        if (hour >= 12 && hour < 19) return 2;
        return 3;
    }

    private string PickNightLine()
    {
        string[] lines = IsCatSkin ? CatNightLines : NightLines;
        return lines[_rng.Next(lines.Length)];
    }

    private void UpdateTimerInterval()
    {
        double activeMs = _lowSpec ? 66 : 33;
        bool active = !_paused && (Now - _lastActivity < 2.5 || _view.IsAnimating || _hovering || _walking);
        double target = active ? activeMs : 250;
        if (Math.Abs(_timer.Interval.TotalMilliseconds - target) > 1)
            _timer.Interval = TimeSpan.FromMilliseconds(target);
    }

    private void OnTick()
    {
        if (_closed || _hiddenForever) return;
        if (DateTime.Now < _hiddenUntil)
        {
            if (IsVisible) Hide();
            return;
        }
        if (_hiddenUntil != DateTime.MinValue)
        {
            _hiddenUntil = DateTime.MinValue;
            Show();
            if (_sceneEventsEnabled) _greetingAt = Now + 0.8;
            Wake();
        }
        if (!IsVisible) return;

        int nowMs = Environment.TickCount;
        double dt = Math.Clamp((nowMs - _lastTickMs) / 1000.0, 0.001, 0.08);
        _lastTickMs = nowMs;

        if (_paused)
        {
            _view.Tick(dt, 0, 0, false);
            UpdateTimerInterval();
            return;
        }

        double now = Now;

        if (_festivalDay != DateTime.Today)
        {
            _festivalDay = DateTime.Today;
            _view.Festival = _outfitsEnabled ? CurrentFestival() : CatPetFestival.None;
        }

        int slot = CurrentTimeSlot();
        if (slot != _periodSlot)
        {
            _periodSlot = slot;
            _view.Period = (PetTimePeriod)slot;
            _nextAmbientAction = now + _rng.Next(16, 32);
        }

        if (_moodEnabled && now >= _nextMoodCheck)
        {
            _nextMoodCheck = now + 8;
            RefreshMood();
        }

        if (_quiet)
        {
            _view.Tick(dt, 0, 0, false);
            UpdateTimerInterval();
            return;
        }

        // 长时间连续打字后提醒起身活动
        if (_sceneEventsEnabled && _typingStartAt > 0 && now - _lastKeyAt < 6 && now - _typingStartAt > 45 * 60)
        {
            _typingStartAt = now;
            _view.PlayAction(PetAction.Stretch);
            _view.Say("打了这么久字，起来活动一下，喝口水吧~");
            Wake();
        }

        // 开场问候 / 隐藏后回来打招呼
        if (_sceneEventsEnabled && _greetingAt > 0 && now >= _greetingAt)
        {
            if (_view.IsIdleCalm)
            {
                _greetingAt = 0;
                _view.Say(BuildGreeting());
                Wake();
            }
            else
            {
                _greetingAt = now + 1.0;
            }
        }

        // 空闲小动作库
        if (_idleActionsEnabled && now >= _nextAmbientAction && _view.IsIdleCalm && now - _lastUserInputAt > 12)
        {
            _nextAmbientAction = now + _rng.Next(18, 42);
            TriggerAmbientAction(slot);
        }

        // 自由漫步 / 主动找人
        if (_wanderEnabled && !_walking && now >= _nextWanderAt && _view.IsIdleCalm && now - _lastUserInputAt > 14 &&
            !_hovering && !_dragging)
        {
            _nextWanderAt = StartWanderOrApproach() ? now + _rng.Next(26, 55) : now + _rng.Next(12, 24);
        }
        UpdateWalking(dt);

        double lookX = 0;
        double lookY = 0;
        if (NativeMethods.GetCursorPos(out POINT point))
        {
            if (_lastCursorX != int.MinValue)
            {
                int dx = point.X - _lastCursorX;
                int dy = point.Y - _lastCursorY;
                bool moved = dx * dx + dy * dy >= 9;
                if (moved)
                {
                    _lastActivity = now;
                    _lastUserInputAt = now;
                }
                if (moved || CatPetView.IsCompanionSkin(_skin))
                {
                    try
                    {
                        Point center = PointToScreen(new Point(ActualWidth * 0.5, ActualHeight * 0.62));
                        DpiScale dpi = VisualTreeHelper.GetDpi(this);
                        double cx = center.X / dpi.DpiScaleX;
                        double cy = center.Y / dpi.DpiScaleY;
                        double rx = point.X / dpi.DpiScaleX - cx;
                        double ry = point.Y / dpi.DpiScaleY - cy;
                        if (CatPetView.IsCompanionSkin(_skin))
                        {
                            double attention = Math.Clamp((180 - Math.Sqrt(rx * rx + ry * ry)) / 80, 0, 1);
                            lookX = Math.Clamp(rx / 48, -1, 1) * attention;
                            lookY = Math.Clamp(ry / 48, -1, 1) * attention;
                        }
                        else
                        {
                            lookX = Math.Clamp(rx / 260.0, -1, 1);
                            lookY = Math.Clamp(ry / 260.0, -1, 1);
                            _view.NudgeReach(rx >= 0 ? 1 : -1, Math.Min(1, Math.Sqrt(dx * dx + dy * dy) / 16.0));
                        }
                    }
                    catch
                    {
                        // 忽略
                    }
                }
            }

            _lastCursorX = point.X;
            _lastCursorY = point.Y;
        }

        _view.Tick(dt, lookX, lookY, true);
        UpdateTimerInterval();
    }

    private bool IsIgnoredKey(int vk)
    {
        if (vk is 0x12 or 0xA4 or 0xA5) return true; // Alt
        if (vk is 0x5B or 0x5C) return true;          // Win
        if (vk is 0x14 or 0x90 or 0x91) return true;  // CapsLock / NumLock / ScrollLock
        if (_skin != CatPetSkin.BongoCat && vk is 0x10 or 0x11 or 0xA0 or 0xA1 or 0xA2 or 0xA3)
            return true;
        return false;
    }

    private static string? KeyLabel(int vk)
    {
        if (vk is 0x10 or 0xA0 or 0xA1) return "Shift";
        if (vk is 0x11 or 0xA2 or 0xA3) return "Ctrl";
        if (vk is >= 0x30 and <= 0x39) return ((char)vk).ToString();
        if (vk is >= 0x41 and <= 0x5A) return ((char)vk).ToString();
        if (vk is >= 0x60 and <= 0x69) return "Num" + (vk - 0x60);
        if (vk is >= 0x70 and <= 0x7B) return "F" + (vk - 0x6F);

        return vk switch
        {
            0x08 => "⌫",
            0x09 => "Tab",
            0x0D => "Enter",
            0x1B => "Esc",
            0x20 => "空格",
            0x21 => "PgUp",
            0x22 => "PgDn",
            0x23 => "End",
            0x24 => "Home",
            0x25 => "←",
            0x26 => "↑",
            0x27 => "→",
            0x28 => "↓",
            0x2D => "Ins",
            0x2E => "Del",
            0xBA => ";",
            0xBB => "=",
            0xBC => ",",
            0xBD => "-",
            0xBE => ".",
            0xBF => "/",
            0xC0 => "`",
            0xDB => "[",
            0xDC => "\\",
            0xDD => "]",
            0xDE => "'",
            _ => null,
        };
    }
}
