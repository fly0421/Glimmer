using System;
using System.Windows;
using Glimmer.Models;
using Glimmer.Engine;

namespace Glimmer.Rendering;

public readonly record struct ThemePlacement(double X, double Y, double SizeScale, double Alpha, Rect Bounds);

/// <summary>Project ambient particles into decorative regions without changing their simulation or cursor gestures.</summary>
public static class ThemeLayoutProjection
{
    public static CursorInfo Unproject(ThemeLayout layout, CursorInfo cursor, double width, double height)
    {
        if (!cursor.Valid || layout == ThemeLayout.FullScreen) return cursor;
        if (width <= 1 || height <= 1) return default;
        double x = cursor.X, y = cursor.Y;
        if (x < 0 || x > width || y < 0 || y > height) return default;
        if (layout == ThemeLayout.Top)
        {
            if (y > height * .28) return default;
            y /= .28;
        }
        else if (layout == ThemeLayout.Bottom)
        {
            if (y < height * .72) return default;
            y = (y - height * .72) / .28;
        }
        else if (layout is ThemeLayout.Sides or ThemeLayout.Corners)
        {
            if (x > width * .22 && x < width * .78) return default;
            x = x >= width * .78 ? width * .5 + (x - width * .78) / .44 : x / .44;
            if (layout == ThemeLayout.Corners)
            {
                if (y > height * .26 && y < height * .74) return default;
                y = y >= height * .74 ? height * .5 + (y - height * .74) / .52 : y / .52;
            }
        }
        return new CursorInfo(true, x, y);
    }

    public static ThemePlacement Project(ThemeLayout layout, double x, double y, double width, double height)
    {
        if (width <= 1 || height <= 1 || layout == ThemeLayout.FullScreen)
            return new(x, y, 1, 1, Rect.Empty);
        var bounds = new Rect(0, 0, width, height);
        double alpha = 1, size = .68;
        if (layout is ThemeLayout.Top or ThemeLayout.Bottom)
        {
            alpha *= Math.Clamp((1 - y / height) / .12, 0, 1);
            if (layout == ThemeLayout.Bottom) alpha *= Math.Clamp(y / height / .10, 0, 1);
            bounds = new Rect(0, layout == ThemeLayout.Top ? 0 : height * .72, width, height * .28);
            y = bounds.Top + y * .28;
        }
        else if (layout is ThemeLayout.Sides or ThemeLayout.Corners)
        {
            bool right = x >= width * .5;
            bounds = new Rect(right ? width * .78 : 0, 0, width * .22, height);
            alpha *= Math.Clamp(Math.Abs(x / width - .5) / .06, 0, 1);
            x = bounds.Left + (right ? x - width * .5 : x) * .44;
            if (layout == ThemeLayout.Corners)
            {
                bool bottom = y >= height * .5;
                bounds = new Rect(bounds.Left, bottom ? height * .74 : 0, bounds.Width, height * .26);
                alpha *= Math.Clamp(Math.Abs(y / height - .5) / .06, 0, 1);
                y = bounds.Top + (bottom ? y - height * .5 : y) * .52;
                size = .54;
            }
        }
        return new(x, y, size, alpha, bounds);
    }
}
