using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Automation;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using Glimmer.Models;
using Glimmer.Services;

namespace Glimmer.Windows;

public partial class SettingsWindow
{
    private readonly CheckBox _cursorEnabled = new();
    private readonly ComboBox _cursorSize = new();
    private readonly CheckBox _cursorHaloEnabled = new();
    private readonly ComboBox _cursorHaloSize = new();
    private readonly TextBlock _cursorStatus = new();
    private readonly Dictionary<CursorPalette, RadioButton> _cursorTiles = new();
    private bool _cursorUiLoading;

    private void InitializeCursorStyles()
    {
        var body=new StackPanel();
        var heading=new Grid();
        heading.ColumnDefinitions.Add(new ColumnDefinition());heading.ColumnDefinitions.Add(new ColumnDefinition { Width=GridLength.Auto });
        var titles=new StackPanel { Margin=new Thickness(0,0,20,0) };
        titles.Children.Add(new TextBlock { Text="桌面助手指针",FontSize=15,FontWeight=FontWeights.SemiBold });
        titles.Children.Add(new TextBlock { Text="指针配色共用形状、大小、热点和光圈设置。关闭功能或正常退出后恢复 Windows 原有样式。",TextWrapping=TextWrapping.Wrap,Margin=new Thickness(0,4,0,0),Style=(Style)FindResource("Hint") });
        heading.Children.Add(titles);
        _cursorEnabled.Style=(Style)FindResource("Switch");_cursorEnabled.VerticalAlignment=VerticalAlignment.Top;
        AutomationProperties.SetName(_cursorEnabled,"启用桌面助手指针");
        Grid.SetColumn(_cursorEnabled,1);heading.Children.Add(_cursorEnabled);body.Children.Add(heading);
        _cursorEnabled.Checked+=CursorStyleToggle_Changed;_cursorEnabled.Unchecked+=CursorStyleToggle_Changed;

        var paletteRow=new StackPanel();
        paletteRow.Children.Add(new TextBlock { Text="指针配色",FontSize=13,FontWeight=FontWeights.SemiBold,Margin=new Thickness(0,18,0,9) });
        var gallery=new WrapPanel();
        foreach(var palette in Enum.GetValues<CursorPalette>())
        {
            var tile=new RadioButton { GroupName="CursorPalette",Style=(Style)FindResource("ChipRadio"),Padding=new Thickness(9),Margin=new Thickness(0,0,9,9),Tag=palette };
            var content=new StackPanel { Orientation=Orientation.Horizontal };
            using var bitmap=CursorArtwork.Draw(palette,64);
            using var stream=new MemoryStream();bitmap.Save(stream,System.Drawing.Imaging.ImageFormat.Png);stream.Position=0;
            var image=new BitmapImage();image.BeginInit();image.CacheOption=BitmapCacheOption.OnLoad;image.StreamSource=stream;image.EndInit();image.Freeze();
            int crop=bitmap.Width/5;
            var pointer=new CroppedBitmap(image,new Int32Rect(crop*2,crop*2,crop,crop));pointer.Freeze();
            var background=new SolidColorBrush((Color)ColorConverter.ConvertFromString(palette is CursorPalette.Midnight or CursorPalette.DesktopAssistant?"#343F50":"#354964"));
            var imageWell=new Border { Child=new Image { Source=pointer,Width=28,Height=28 },Background=background,CornerRadius=new CornerRadius(7),Margin=new Thickness(0,0,8,0) };
            content.Children.Add(imageWell);
            content.Children.Add(new TextBlock { Text=CursorArtwork.PaletteName(palette),VerticalAlignment=VerticalAlignment.Center,FontWeight=FontWeights.SemiBold });
            tile.Content=content;
            AutomationProperties.SetName(tile,CursorArtwork.PaletteName(palette)+"指针配色");
            tile.Checked+=(_,_)=>
            {
                if(_loading||_cursorUiLoading)return;
                _settings.CursorPalette=palette;
                ApplyCursorStyleUi();
            };
            _cursorTiles.Add(palette,tile);gallery.Children.Add(tile);
        }
        paletteRow.Children.Add(gallery);body.Children.Add(paletteRow);

        var sizeRow=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,5,0,10) };
        sizeRow.Children.Add(new TextBlock { Text="指针大小",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,14,0) });
        _cursorSize.Style=(Style)FindResource("ComboChip");_cursorSize.ItemContainerStyle=(Style)FindResource("ComboItem");
        _cursorSize.ItemsSource=new[]{24,28,32,36,40,48,56,64};_cursorSize.Width=120;
        _cursorSize.SelectionChanged+=(_,_)=>
        {
            if(_loading||_cursorUiLoading||_cursorSize.SelectedItem is not int size)return;
            _settings.CursorSize=size;ApplyCursorStyleUi();
        };
        sizeRow.Children.Add(_cursorSize);sizeRow.Children.Add(new TextBlock { Text="px",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0) });body.Children.Add(sizeRow);
        var haloRow=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,4,0,10) };
        haloRow.Children.Add(new TextBlock { Text="蓝色光圈",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,14,0) });
        _cursorHaloEnabled.Style=(Style)FindResource("Switch");_cursorHaloEnabled.VerticalAlignment=VerticalAlignment.Center;
        AutomationProperties.SetName(_cursorHaloEnabled,"显示蓝色光圈");
        _cursorHaloEnabled.Checked+=CursorHaloToggle_Changed;_cursorHaloEnabled.Unchecked+=CursorHaloToggle_Changed;
        haloRow.Children.Add(_cursorHaloEnabled);body.Children.Add(haloRow);
        var haloSizeRow=new StackPanel { Orientation=Orientation.Horizontal,Margin=new Thickness(0,0,0,12) };
        haloSizeRow.Children.Add(new TextBlock { Text="光圈大小",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(0,0,14,0) });
        _cursorHaloSize.Style=(Style)FindResource("ComboChip");_cursorHaloSize.ItemContainerStyle=(Style)FindResource("ComboItem");_cursorHaloSize.Width=120;
        AutomationProperties.SetName(_cursorHaloSize,"蓝色光圈直径");
        _cursorHaloSize.SelectionChanged+=(_,_)=>
        {
            if(_loading||_cursorUiLoading||_cursorHaloSize.SelectedItem is not int size)return;
            _settings.CursorHaloSize=size;ApplyCursorStyleUi();
        };
        haloSizeRow.Children.Add(_cursorHaloSize);haloSizeRow.Children.Add(new TextBlock { Text="px",VerticalAlignment=VerticalAlignment.Center,Margin=new Thickness(8,0,0,0) });body.Children.Add(haloSizeRow);
        var restore=new Button { Content="恢复 Windows 鼠标",Style=(Style)FindResource("GhostButton"),HorizontalAlignment=HorizontalAlignment.Left,Padding=new Thickness(12,7,12,7) };
        restore.Click+=(_,_)=> { _host.RestoreWindowsCursor();LoadCursorStyleUi(); };
        body.Children.Add(restore);
        _cursorStatus.Style=(Style)FindResource("Hint");_cursorStatus.Margin=new Thickness(0,10,0,0);body.Children.Add(_cursorStatus);
        body.Children.Add(new TextBlock { Text="配色只改变指针颜色，不会改变外形或重置光圈。部分软件和游戏使用自己的指针，可能不受影响。",Style=(Style)FindResource("Hint"),Margin=new Thickness(0,12,0,0) });
        InteractionCursor.Children.Add(new Border { Child=body,Style=(Style)FindResource("Card") });
    }
    private void LoadCursorStyleUi()
    {
        if(_cursorTiles.Count==0)return;
        _cursorUiLoading=true;
        try
        {
            _cursorEnabled.IsChecked=_settings.CursorStyleEnabled;
            foreach(var pair in _cursorTiles)pair.Value.IsChecked=pair.Key==_settings.CursorPalette;
            if(!_cursorSize.Items.Contains(_settings.CursorSize)) _cursorSize.ItemsSource=new[]{_settings.CursorSize,24,28,32,36,40,48,56,64};
            _cursorSize.SelectedItem=_settings.CursorSize;
            _cursorHaloEnabled.IsChecked=_settings.CursorHaloEnabled;
            var haloSizes=new List<int>{48,64,80,96,112,128,144,160,192,224,256};
            if(!haloSizes.Contains(_settings.CursorHaloSize)){haloSizes.Add(_settings.CursorHaloSize);haloSizes.Sort();}
            _cursorHaloSize.ItemsSource=haloSizes;
            _cursorHaloSize.SelectedItem=_settings.CursorHaloSize;
            _cursorHaloSize.IsEnabled=_settings.CursorHaloEnabled;
            _cursorStatus.Text=_host.CursorStyleStatus;
        }
        finally{_cursorUiLoading=false;}
    }
    private void CursorStyleToggle_Changed(object sender,RoutedEventArgs e)
    {
        if(_loading||_cursorUiLoading)return;
        _settings.CursorStyleEnabled=_cursorEnabled.IsChecked==true;
        ApplyCursorStyleUi();
    }
    private void CursorHaloToggle_Changed(object sender,RoutedEventArgs e)
    {
        if(_loading||_cursorUiLoading)return;
        _settings.CursorHaloEnabled=_cursorHaloEnabled.IsChecked==true;
        _cursorHaloSize.IsEnabled=_settings.CursorHaloEnabled;
        ApplyCursorStyleUi();
    }
    private void ApplyCursorStyleUi()
    {
        _host.RefreshCursorStyle();_host.SaveNow();_cursorStatus.Text=_host.CursorStyleStatus;
    }
}
