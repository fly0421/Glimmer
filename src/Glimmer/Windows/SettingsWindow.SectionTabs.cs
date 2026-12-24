using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private readonly Dictionary<ScrollViewer, Grid> _sectionTabPages = new();

    private void InitializeSectionTabs()
    {
        AddSectionTabs(PageParticles,
            ("粒子外观", 1), ("性能与帧率", 1), ("自定义素材", 1));
        AddSectionTabs(PageSchedule,
            ("定时省电", 1), ("定时关机", 1), ("专注模式", 1), ("日常提醒", 2));
        AddSectionTabs(PageWeather,
            ("天气预报", 1), ("天气联动", 1));
        AddSectionTabs(PageAutomation,
            ("智能时段", 1), ("节日主题", 1), ("主题轮换", 1), ("软件规则", 1));
        AddSectionTabs(PageWidgets,
            ("桌面宠物", 1), ("桌面挂件", 1), ("天气浮窗", 1), ("便签待办", 1), ("位置编辑", 1), ("一键隐藏", 1));
        AddSectionTabs(PageDisplay,
            ("显示模式", 1), ("多显示器", 1), ("系统监控", 1), ("全屏暂停", 1));
        AddSectionTabs(PageSystem,
            ("开机启动", 1), ("界面主题", 1), ("托盘图标", 1), ("快捷键", 1), ("桌面自检", 1), ("备份与恢复", 3));
    }

    private void AddSectionTabs(ScrollViewer page, params (string Label, int Count)[] groups)
    {
        if (page.Parent is not Grid parent || page.Content is not StackPanel body ||
            body.Children.Count < 3 || groups.Length < 2) return;

        UIElement[] sections = body.Children.Cast<UIElement>().Skip(2).ToArray();
        var header = new StackPanel { Margin = new Thickness(0, 0, 8, 10) };
        UIElement title = body.Children[0];
        UIElement hint = body.Children[1];
        body.Children.Remove(title);
        body.Children.Remove(hint);
        header.Children.Add(title);
        if (hint is FrameworkElement hintElement)
            hintElement.Margin = new Thickness(0, 0, 0, 8);
        header.Children.Add(hint);

        var tabBar = new WrapPanel();
        header.Children.Add(tabBar);
        var tabs = new List<RadioButton>();
        int firstSection = 0;
        for (int groupIndex = 0; groupIndex < groups.Length; groupIndex++)
        {
            var group = groups[groupIndex];
            int count = groupIndex == groups.Length - 1
                ? sections.Length - firstSection
                : Math.Min(group.Count, sections.Length - firstSection);
            UIElement[] groupSections = sections.Skip(firstSection).Take(count).ToArray();
            firstSection += count;

            var tab = new RadioButton
            {
                Content = group.Label,
                GroupName = $"SectionTabs_{page.Name}",
                Style = (Style)FindResource("ChipRadio"),
                Margin = new Thickness(0, 0, 8, 8),
            };
            tab.Checked += (_, _) =>
            {
                foreach (UIElement section in sections) section.Visibility = Visibility.Collapsed;
                foreach (UIElement section in groupSections) section.Visibility = Visibility.Visible;
                page.ScrollToTop();
            };
            tabBar.Children.Add(tab);
            tabs.Add(tab);
        }

        var shell = new Grid { Visibility = page.Visibility };
        shell.RowDefinitions.Add(new RowDefinition { Height = GridLength.Auto });
        shell.RowDefinitions.Add(new RowDefinition { Height = new GridLength(1, GridUnitType.Star) });
        int originalIndex = parent.Children.IndexOf(page);
        Grid.SetRow(shell, Grid.GetRow(page));
        Grid.SetColumn(shell, Grid.GetColumn(page));
        Grid.SetRowSpan(shell, Grid.GetRowSpan(page));
        Grid.SetColumnSpan(shell, Grid.GetColumnSpan(page));
        parent.Children.Remove(page);
        page.Visibility = Visibility.Visible;
        Grid.SetRow(page, 1);
        shell.Children.Add(header);
        shell.Children.Add(page);
        parent.Children.Insert(originalIndex, shell);
        _sectionTabPages.Add(page, shell);
        tabs[0].IsChecked = true;
    }

    private void SetSectionPageVisibility(ScrollViewer page, bool visible)
    {
        if (_sectionTabPages.TryGetValue(page, out Grid? shell))
            shell.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
        else
            page.Visibility = visible ? Visibility.Visible : Visibility.Collapsed;
    }
}
