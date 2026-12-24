using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glimmer.Engine;

namespace Glimmer.Windows;

public sealed class ThemeSelectionEventArgs : EventArgs
{
    public ThemeKind Theme { get; }
    public ThemeSelectionEventArgs(ThemeKind theme) => Theme = theme;
}

public partial class ThemeGallery : UserControl
{
    private bool _ready, _syncing;
    private ThemeCategory? _category;
    private ThemeKind _selected = ThemeKind.Snow;
    private readonly Dictionary<ThemeKind, RadioButton> _cards = new();
    private readonly HashSet<ThemeKind> _favorites = new();
    public event Action<ThemeKind>? FavoriteToggled;

    public void SetFavorites(IEnumerable<ThemeKind> favorites)
    {
        if (_favorites.SetEquals(favorites)) return;
        _favorites.Clear();
        _favorites.UnionWith(favorites);
        RenderThemes();
    }

    private void FavoritesOnly_Changed(object sender, RoutedEventArgs e)
    {
        if (_ready) RenderThemes();
    }
    private readonly string _choiceGroup = "GalleryThemes" + Guid.NewGuid().ToString("N");
    private readonly string _categoryGroup = "GalleryCategories" + Guid.NewGuid().ToString("N");
    public IReadOnlyList<ThemeKind> VisibleThemes { get; private set; } = Array.Empty<ThemeKind>();
    public ThemeKind SelectedTheme => _selected;
    public event EventHandler<ThemeSelectionEventArgs>? ThemeSelected;
    public event EventHandler<ThemeSelectionEventArgs>? PreviewRequested;

    public ThemeGallery()
    {
        InitializeComponent(); _ready = true;
        BuildCategories(); RenderThemes();
    }

    public void SelectTheme(ThemeKind kind)
    {
        _selected = kind; _syncing = true;
        foreach (var pair in _cards) pair.Value.IsChecked = pair.Key == kind;
        _syncing = false; UpdateCurrent();
    }

    public void SetFilter(ThemeCategory? category, string? query = null)
    {
        _syncing = true; _category = category; SearchBox.Text = query ?? ""; _syncing = false;
        BuildCategories(); RenderThemes();
    }

    private void BuildCategories()
    {
        CategoryPanel.Children.Clear();
        AddCategory(null, "全部", ThemeCatalog.Order.Length);
        foreach (ThemeCategoryInfo group in ThemeCategoryCatalog.Groups)
            AddCategory(group.Id, group.Name, ThemeCategoryCatalog.ThemesIn(group.Id).Count);
    }

    private void AddCategory(ThemeCategory? id, string name, int count)
    {
        var button = new RadioButton
        {
            GroupName = _categoryGroup, Style = (Style)FindResource("GalleryCategory"),
            Content = $"{name}  {count}", Tag = id,
            Margin = new Thickness(0, 0, 7, 7), IsChecked = _category == id,
        };
        button.Checked += (_, _) =>
        {
            if (_syncing) return;
            _category = id; RenderThemes();
        };
        CategoryPanel.Children.Add(button);
    }

    private void RenderThemes()
    {
        if (!_ready) return;
        ThemeGroups.Children.Clear(); _cards.Clear();
        string query = SearchBox.Text.Trim();
        SearchPlaceholder.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        VisibleThemes = ThemeCategoryCatalog.Filter(_category, query)
            .Where(t => FavoritesOnlyToggle.IsChecked != true || _favorites.Contains(t)).ToArray();
        FavoriteSummary.Text = $"已收藏 {_favorites.Count} 款主题";
        var hits = new HashSet<ThemeKind>(VisibleThemes);
        GallerySummary.Text = $"显示 {VisibleThemes.Count} / {ThemeCatalog.Order.Length} 款主题 · {ThemeCategoryCatalog.Groups.Count} 个分类";
        ThemeListScroll.ScrollToTop();
        EmptyState.Visibility = hits.Count == 0 ? Visibility.Visible : Visibility.Collapsed;
        foreach (ThemeCategoryInfo group in ThemeCategoryCatalog.Groups)
        {
            ThemeKind[] kinds = ThemeCategoryCatalog.ThemesIn(group.Id).Where(hits.Contains).ToArray();
            if (kinds.Length == 0) continue;
            var heading = new Grid { Margin = new Thickness(2, 8, 6, 7) };
            var title = new TextBlock { Text = $"{group.Symbol}  {group.Name}", FontSize = 13, FontWeight = FontWeights.SemiBold };
            title.SetResourceReference(TextBlock.ForegroundProperty, "TextBrush");
            heading.Children.Add(title);
            var count = new TextBlock { Text = $"{kinds.Length} 款", FontSize = 11, HorizontalAlignment = HorizontalAlignment.Right, VerticalAlignment = VerticalAlignment.Center };
            count.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); heading.Children.Add(count);
            ThemeGroups.Children.Add(heading);
            var cards = new WrapPanel { Margin = new Thickness(0, 0, 0, 8) };
            foreach (ThemeKind kind in kinds) cards.Children.Add(CreateCard(kind, group));
            ThemeGroups.Children.Add(cards);
        }
        UpdateCurrent();
    }

    private RadioButton CreateCard(ThemeKind kind, ThemeCategoryInfo group)
    {
        ThemeDefinition theme = ThemeCatalog.Get(kind);
        var content = new StackPanel();
        var top = new Grid { Height = 24, Margin = new Thickness(0, -2, 0, -2) };
        var preview = new Button { Content = "▶", FontSize = 10,
            Style = (Style)FindResource("FavoriteIconButton"), HorizontalAlignment = HorizontalAlignment.Left,
            ToolTip = "动态预览 · " + theme.Name };
        System.Windows.Automation.AutomationProperties.SetName(preview, "预览主题：" + theme.Name);
        System.Windows.Automation.AutomationProperties.SetAutomationId(preview, "PreviewTheme" + kind);
        preview.Click += (_, e) => { e.Handled = true; PreviewRequested?.Invoke(this, new ThemeSelectionEventArgs(kind)); };
        top.Children.Add(preview);
        var colors = new StackPanel { Orientation = Orientation.Horizontal, HorizontalAlignment = HorizontalAlignment.Right, Margin = new Thickness(0, 5, 24, 0) };
        foreach (uint c in theme.Colors.Take(3)) colors.Children.Add(new Border
        {
            Width = 6, Height = 6, CornerRadius = new CornerRadius(3), Margin = new Thickness(2, 0, 0, 0),
            Background = new SolidColorBrush(Color.FromRgb((byte)(c >> 16), (byte)(c >> 8), (byte)c)),
        });
        top.Children.Add(colors);
        var favorite = new Button
        {
            Content = _favorites.Contains(kind) ? "★" : "☆",
            Style = (Style)FindResource("FavoriteIconButton"),
            HorizontalAlignment = HorizontalAlignment.Right,
            ToolTip = _favorites.Contains(kind) ? "取消收藏" : "收藏主题",
        };
        favorite.Click += (_, e) =>
        {
            e.Handled = true;
            if (!_favorites.Remove(kind)) _favorites.Add(kind);
            favorite.Content = _favorites.Contains(kind) ? "★" : "☆";
            favorite.ToolTip = _favorites.Contains(kind) ? "取消收藏" : "收藏主题";
            FavoriteSummary.Text = $"已收藏 {_favorites.Count} 款主题";
            FavoriteToggled?.Invoke(kind);
            if (FavoritesOnlyToggle.IsChecked == true) RenderThemes();
        };
        top.Children.Add(favorite);
        content.Children.Add(top);
        content.Children.Add(new TextBlock { Text = theme.Name, FontSize = 12, FontWeight = FontWeights.SemiBold, TextTrimming = TextTrimming.CharacterEllipsis });
        var hint = new TextBlock { Text = theme.Hint, FontSize = 9.5, TextWrapping = TextWrapping.NoWrap, TextTrimming = TextTrimming.CharacterEllipsis, Margin = new Thickness(0, 2, 0, 0) };
        hint.SetResourceReference(TextBlock.ForegroundProperty, "SubTextBrush"); content.Children.Add(hint);
        var card = new RadioButton
        {
            Style = (Style)FindResource("GalleryCard"), Width = 116, Height = 70,
            GroupName = _choiceGroup, Tag = kind, Content = content,
            Margin = new Thickness(0, 0, 6, 6), IsChecked = kind == _selected,
            ToolTip = theme.Name + " · " + theme.Hint,
        };
        card.Checked += (_, _) =>
        {
            if (_syncing || kind == _selected) return;
            _selected = kind; UpdateCurrent();
            ThemeSelected?.Invoke(this, new ThemeSelectionEventArgs(kind));
        };
        _cards[kind] = card;
        return card;
    }

    private void UpdateCurrent() => CurrentThemeText.Text =
        $"正在使用：{ThemeCatalog.Get(_selected).Name}   ·   {ThemeCategoryCatalog.InfoFor(_selected).Name}";
    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) { if (_ready && !_syncing) RenderThemes(); }
    private void ClearSearch_Click(object sender, RoutedEventArgs e) => SearchBox.Clear();
    private void LocateCurrent_Click(object sender, RoutedEventArgs e)
    {
        SetFilter(ThemeCategoryCatalog.CategoryFor(_selected));
        if (_cards.TryGetValue(_selected, out RadioButton? card)) { card.Focus(); card.BringIntoView(); }
    }
}
