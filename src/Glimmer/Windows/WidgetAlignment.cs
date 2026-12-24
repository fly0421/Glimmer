using System;
using System.Collections.Generic;
using System.Linq;
using System.Windows;

namespace Glimmer.Windows;

internal readonly record struct WidgetSnapResult(Rect Bounds, double? GuideX, double? GuideY);

internal static class WidgetAlignment
{
    internal static WidgetSnapResult Snap(Rect requested, Rect work, IEnumerable<Rect> others, double threshold = 10)
    {
        double x = Math.Clamp(requested.X, work.Left, Math.Max(work.Left, work.Right - requested.Width));
        double y = Math.Clamp(requested.Y, work.Top, Math.Max(work.Top, work.Bottom - requested.Height));
        var xs = new List<(double Position, double Guide)> { (work.Left, work.Left), (work.Right - requested.Width, work.Right), (work.Left + (work.Width - requested.Width) / 2, work.Left + work.Width / 2) };
        var ys = new List<(double Position, double Guide)> { (work.Top, work.Top), (work.Bottom - requested.Height, work.Bottom), (work.Top + (work.Height - requested.Height) / 2, work.Top + work.Height / 2) };
        foreach (var rect in others)
        {
            xs.Add((rect.Left, rect.Left)); xs.Add((rect.Right - requested.Width, rect.Right));
            xs.Add((rect.Left + (rect.Width - requested.Width) / 2, rect.Left + rect.Width / 2));
            ys.Add((rect.Top, rect.Top)); ys.Add((rect.Bottom - requested.Height, rect.Bottom));
            ys.Add((rect.Top + (rect.Height - requested.Height) / 2, rect.Top + rect.Height / 2));
        }
        var sx = xs.Where(v => v.Position >= work.Left && v.Position <= Math.Max(work.Left, work.Right - requested.Width))
            .OrderBy(v => Math.Abs(v.Position - x)).First();
        var sy = ys.Where(v => v.Position >= work.Top && v.Position <= Math.Max(work.Top, work.Bottom - requested.Height))
            .OrderBy(v => Math.Abs(v.Position - y)).First();
        double? gx = null, gy = null;
        if (Math.Abs(sx.Position - x) <= threshold) { x = sx.Position; gx = sx.Guide; }
        if (Math.Abs(sy.Position - y) <= threshold) { y = sy.Position; gy = sy.Guide; }
        return new WidgetSnapResult(new Rect(x, y, requested.Width, requested.Height), gx, gy);
    }
}
