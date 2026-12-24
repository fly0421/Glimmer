using System;
using System.Collections.Generic;
using System.Windows;
using Glimmer.Engine;
using Glimmer.Models;
using Drawing = System.Drawing;
using WinForms = System.Windows.Forms;

namespace Glimmer.Services;

public sealed class TrayService : IDisposable
{
    private readonly WinForms.NotifyIcon _icon;
    private readonly WinForms.ToolStripMenuItem _pauseItem;
    private readonly WinForms.ToolStripMenuItem _desktopHideItem;
    private readonly WinForms.ToolStripMenuItem _temporaryPauseItem;
    private readonly Dictionary<ThemeKind, WinForms.ToolStripMenuItem> _themeItems = new();
    private readonly ProcessPerformance _performance = new();
    private readonly WinForms.Timer _perfTimer;
    private ThemeKind _currentTheme = ThemeKind.Snow;
    private TrayIconKind _iconKind = TrayIconKind.Snowflake;
    private bool _paused;
    private bool _desktopHidden;
    private UiTheme? _menuTheme;

    public event Action? ShowSettingsRequested;
    public event Action? QuickPanelRequested;
    public event Action? EditWidgetsRequested;
    public event Action? CleanupRequested;
    public event Action? ToggleTemporaryPauseRequested;
    public event Action? ToggleRequested;
    public event Action? ToggleDesktopHiddenRequested;
    public event Action<ThemeKind>? ThemeSelected;
    public event Action? ExitRequested;

    public TrayService()
    {
        var menu = new WinForms.ContextMenuStrip();

        var showItem = new WinForms.ToolStripMenuItem("打开设置") { Image = TrayMenuRenderer.Icon("\uE713") };
        showItem.Font = new Drawing.Font(showItem.Font, Drawing.FontStyle.Bold);
        showItem.Click += (_, _) => ShowSettingsRequested?.Invoke();

        _pauseItem = new WinForms.ToolStripMenuItem("暂停特效") { Image = TrayMenuRenderer.Icon("\uE769") };
        _pauseItem.Click += (_, _) => ToggleRequested?.Invoke();

        var themeMenu = new WinForms.ToolStripMenuItem("切换主题") { Image = TrayMenuRenderer.Icon("\uE790") };
        foreach (ThemeCategoryInfo group in ThemeCategoryCatalog.Groups)
        {
            var categoryItem = new WinForms.ToolStripMenuItem(group.Name) { ToolTipText = group.Description };
            foreach (ThemeKind kind in ThemeCategoryCatalog.ThemesIn(group.Id))
            {
                var themeItem = new WinForms.ToolStripMenuItem(ThemeCatalog.Get(kind).Name) { Tag = kind };
                themeItem.Click += (sender, _) =>
                {
                    if (sender is WinForms.ToolStripMenuItem item && item.Tag is ThemeKind selected)
                        ThemeSelected?.Invoke(selected);
                };
                _themeItems[kind] = themeItem;
                categoryItem.DropDownItems.Add(themeItem);
            }
            themeMenu.DropDownItems.Add(categoryItem);
        }

        var exitItem = new WinForms.ToolStripMenuItem("退出拾光桌") { Tag = "exit", Image = TrayMenuRenderer.Icon("\uE8BB") };
        exitItem.Click += (_, _) => ExitRequested?.Invoke();

        menu.Items.Add(showItem);
        menu.Items.Add(_pauseItem);
        menu.Items.Add(themeMenu);
        _desktopHideItem = new WinForms.ToolStripMenuItem("一键隐藏") { ToolTipText = "Ctrl+Alt+H · 隐藏特效与所有挂件，再按一次恢复" };
        _desktopHideItem.Click += (_, _) => ToggleDesktopHiddenRequested?.Invoke();
        menu.Items.Add(_desktopHideItem);
        var quickItem = new WinForms.ToolStripMenuItem("快捷控制面板") { Tag = "quick", ToolTipText = "Ctrl+Alt+Q" };
        quickItem.Click += (_, _) => QuickPanelRequested?.Invoke();
        menu.Items.Add(quickItem);
        var editItem = new WinForms.ToolStripMenuItem("编辑挂件位置") { Tag = "widgets" };
        editItem.Click += (_, _) => EditWidgetsRequested?.Invoke();
        menu.Items.Add(editItem);
        var cleanItem = new WinForms.ToolStripMenuItem("清理内存");
        cleanItem.Click += (_, _) => CleanupRequested?.Invoke();
        menu.Items.Add(cleanItem);
        _temporaryPauseItem = new WinForms.ToolStripMenuItem("暂停 30 分钟");
        _temporaryPauseItem.Click += (_, _) => ToggleTemporaryPauseRequested?.Invoke();
        menu.Items.Add(_temporaryPauseItem);
        menu.Items.Add(new WinForms.ToolStripSeparator());
        var cancelItem = new WinForms.ToolStripMenuItem("取消") { Image = TrayMenuRenderer.Icon("\uE72B") };
        cancelItem.Click += (_, _) => menu.Close();
        menu.Items.Add(cancelItem);
        menu.Items.Add(exitItem);

        TrayMenuRenderer.Style(menu);

        _icon = new WinForms.NotifyIcon
        {
            Icon = LoadIcon(_iconKind),
            Text = "拾光桌",
            Visible = true,
            ContextMenuStrip = menu,
        };

        _icon.DoubleClick += (_, _) => ShowSettingsRequested?.Invoke();
        _icon.MouseClick += (_, e) => { if (e.Button == WinForms.MouseButtons.Left) QuickPanelRequested?.Invoke(); };

        _perfTimer = new WinForms.Timer { Interval = 1000 };
        _perfTimer.Tick += (_, _) => UpdateTooltip();
        _perfTimer.Start();
        UpdateTooltip();
    }

    public void SetUiTheme(UiTheme theme)
    {
        if (_menuTheme == theme) return;
        _menuTheme = theme;
        UiPaletteCatalog.ApplyMenuResources(theme);
        UiPalette palette = UiPaletteCatalog.Get(theme);
        if (_icon.ContextMenuStrip is not { } menu) return;
        TrayMenuRenderer.ApplyPalette(menu, palette);
        string[] glyphs = { "\uE713", _paused ? "\uE768" : "\uE769", "\uE790", "\uE7B3", "\uE80F", "\uE70F", "\uE9CE", "\uE823", "", "\uE72B", "\uE8BB" };
        for (int i = 0; i < menu.Items.Count; i++)
        {
            if (glyphs[i].Length == 0) continue;
            var previous = menu.Items[i].Image;
            menu.Items[i].Image = TrayMenuRenderer.Icon(glyphs[i], Drawing.ColorTranslator.FromHtml(palette.Accent));
            previous?.Dispose();
        }
    }

    private double _fps;
    public bool ContextMenuOpen => _icon.ContextMenuStrip?.Visible == true;
    public void ShowContextMenuAtCursor()
    {
        if (_icon.ContextMenuStrip is not { } menu) return;
        menu.Close();
        menu.Show(WinForms.Cursor.Position);
    }

    public void CloseContextMenuIfHidden(bool hidden)
    {
        if (hidden) _icon.ContextMenuStrip?.Close();
    }

    public void SetTemporaryPause(bool paused)
    {
        _temporaryPauseItem.Text = paused ? "取消临时暂停" : "暂停 30 分钟";
        _temporaryPauseItem.Checked = paused;
    }
    public void SetDesktopHidden(bool hidden)
    {
        _desktopHidden = hidden;
        _desktopHideItem.Text = hidden ? "一键恢复" : "一键隐藏";
        _desktopHideItem.Checked = hidden;
        UpdateTooltip();
    }

    /// <summary>把当前实际帧率同步到托盘悬浮提示,方便关闭设置面板后查看。</summary>
    public void SetFps(double fps) => _fps = fps;

    private void UpdateTooltip()
    {
        _performance.Update();
        string state = _desktopHidden ? "挂件已隐藏" : _paused ? "已暂停" : ThemeCatalog.Get(_currentTheme).Name;
        string text = $"拾光桌 · {state} · {_performance.DescribeCompact()}";
        if (_fps > 0.5)
        {
            text += $" · {_fps:0} FPS";
        }

        try
        {
            _icon.Text = text;
        }
        catch
        {
            // 忽略
        }
    }

    public void SetPaused(bool paused)
    {
        _paused = paused;
        var previousIcon = _pauseItem.Image;
        _pauseItem.Image = TrayMenuRenderer.Icon(paused ? "\uE768" : "\uE769", Drawing.ColorTranslator.FromHtml(UiPaletteCatalog.Get(_menuTheme ?? UiTheme.Dark).Accent));
        previousIcon?.Dispose();
        _pauseItem.Text = paused ? "恢复特效" : "暂停特效";
        UpdateTooltip();
    }

    public void SetCurrentTheme(ThemeKind current)
    {
        _currentTheme = current;
        foreach (var pair in _themeItems)
            if (pair.Value.OwnerItem is WinForms.ToolStripMenuItem parent) parent.Checked = false;
        foreach (KeyValuePair<ThemeKind, WinForms.ToolStripMenuItem> pair in _themeItems)
        {
            pair.Value.Checked = pair.Key == current;
            if (pair.Key == current && pair.Value.OwnerItem is WinForms.ToolStripMenuItem parent) parent.Checked = true;
        }

        UpdateTooltip();
    }

    public void SetIcon(TrayIconKind kind)
    {
        if (kind == _iconKind) return;

        try
        {
            _icon.Icon = LoadIcon(kind);
            _iconKind = kind;
        }
        catch
        {
            // 忽略,保留原图标
        }
    }

    public void ShowBalloon(string title, string text)
    {
        try
        {
            _icon.ShowBalloonTip(2500, title, text, WinForms.ToolTipIcon.Info);
        }
        catch
        {
            // 忽略
        }
    }

    private static Drawing.Icon LoadIcon(TrayIconKind kind)
    {
        try
        {
            string path = kind switch
            {
                TrayIconKind.Sparkle => "pack://application:,,,/icons/sparkle.ico",
                TrayIconKind.Firefly => "pack://application:,,,/icons/firefly.ico",
                TrayIconKind.Leaf => "pack://application:,,,/icons/leaf.ico",
                TrayIconKind.Bubble => "pack://application:,,,/icons/bubble.ico",
                TrayIconKind.Planet => "pack://application:,,,/icons/planet.ico",
                TrayIconKind.Moon => "pack://application:,,,/icons/moon.ico",
                TrayIconKind.Cloud => "pack://application:,,,/icons/cloud.ico",
                TrayIconKind.Heart => "pack://application:,,,/icons/heart.ico",
                TrayIconKind.Diamond => "pack://application:,,,/icons/diamond.ico",
                TrayIconKind.Flame => "pack://application:,,,/icons/flame.ico",
                TrayIconKind.Bolt => "pack://application:,,,/icons/bolt.ico",
                _ => "pack://application:,,,/app.ico",
            };

            var resource = Application.GetResourceStream(new Uri(path));
            if (resource?.Stream != null)
            {
                return new Drawing.Icon(resource.Stream);
            }
        }
        catch
        {
            // 回退到系统图标
        }

        return Drawing.SystemIcons.Application;
    }

    private static void DisposeMenuImages(WinForms.ToolStripItemCollection items)
    {
        foreach (WinForms.ToolStripItem item in items)
        {
            item.Image?.Dispose();
            if (item is WinForms.ToolStripMenuItem child) DisposeMenuImages(child.DropDownItems);
        }
    }

    public void Dispose()
    {
        try
        {
            _perfTimer.Stop();
            _perfTimer.Dispose();
            _performance.Dispose();
            _icon.Visible = false;
            if (_icon.ContextMenuStrip is { } menu)
            {
                DisposeMenuImages(menu.Items);
                menu.Dispose();
            }
            _icon.Dispose();
        }
        catch
        {
            // 忽略
        }
    }
}
