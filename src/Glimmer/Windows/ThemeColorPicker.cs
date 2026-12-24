using System;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Glimmer.Engine;

namespace Glimmer.Windows;

internal static class ThemeColorPicker
{
    public static void Populate(Panel panel, ThemeKind theme, int selected, Action<int> changed)
    {
        panel.Children.Clear();
        for (int i = 0; i < 3; i++)
        {
            int index = i;
            ThemeColorVariant? variant = ThemeColorCatalog.Get(theme, index);
            var row = new StackPanel { Orientation = Orientation.Horizontal };
            uint color = variant?.Midtone ?? ThemeCatalog.Get(theme).Colors[0];
            row.Children.Add(new Border { Width = 9, Height = 9, CornerRadius = new CornerRadius(5),
                Background = new SolidColorBrush(Color.FromRgb((byte)(color >> 16), (byte)(color >> 8), (byte)color)),
                Margin = new Thickness(0, 0, 6, 0), VerticalAlignment = VerticalAlignment.Center });
            row.Children.Add(new TextBlock { Text = variant?.Name ?? "原色", FontSize = 11 });
            var button = new Button { Content = row, Padding = new Thickness(10, 5, 10, 5),
                Margin = new Thickness(0, 0, 5, 0), FontWeight = selected == index ? FontWeights.Bold : FontWeights.Normal };
            button.SetResourceReference(FrameworkElement.StyleProperty, "GhostButton");
            button.SetResourceReference(Control.BackgroundProperty, selected == index ? "ChipSelectedBrush" : "ChipBrush");
            button.SetResourceReference(Control.BorderBrushProperty, selected == index ? "AccentBrush" : "ChipLineBrush");
            button.SetResourceReference(Control.ForegroundProperty, selected == index ? "AccentBrush" : "TextBrush");
            System.Windows.Automation.AutomationProperties.SetAutomationId(button, "ThemeColorVariant" + index);
            System.Windows.Automation.AutomationProperties.SetName(button, variant?.Name ?? "原色");
            button.Click += (_, _) => changed(index);
            panel.Children.Add(button);
        }
    }
}
